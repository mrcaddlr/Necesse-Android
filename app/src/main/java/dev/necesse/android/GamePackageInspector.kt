package dev.necesse.android

import android.content.Context
import android.net.Uri
import androidx.documentfile.provider.DocumentFile
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.io.ByteArrayInputStream
import java.util.jar.Manifest
import java.util.zip.ZipInputStream

data class JarInfo(
    val name: String,
    val relativePath: String,
    val sizeBytes: Long,
    val title: String?,
    val version: String?,
    val mainClass: String?,
    val lwjglModules: Set<String>
)

data class NativeLibraryInfo(
    val name: String,
    val relativePath: String,
    val sizeBytes: Long,
    val detectedAbi: String
)

data class PackageReport(
    val rootName: String,
    val totalFiles: Int,
    val totalBytes: Long,
    val jars: List<JarInfo>,
    val nativeLibraries: List<NativeLibraryInfo>,
    val warnings: List<String>
) {
    val hasNecesseJar: Boolean
        get() = jars.any { it.name.equals("Necesse.jar", ignoreCase = true) }

    val lwjglModules: Set<String>
        get() = jars.flatMap { it.lwjglModules }.toSortedSet()
}

object GamePackageInspector {
    private const val MAX_DEPTH = 12
    private const val MAX_FILES = 20_000
    private const val MAX_DIRECTORIES = 5_000
    private const val MAX_MANIFEST_BYTES = 1_048_576
    private const val MAX_JAR_ENTRIES = 100_000
    private const val MAX_JAR_UNCOMPRESSED_BYTES = 128L * 1_048_576L

    suspend fun inspect(context: Context, treeUri: Uri): PackageReport = withContext(Dispatchers.IO) {
        val root = DocumentFile.fromTreeUri(context, treeUri)
            ?: error("The selected folder is no longer available.")

        val jars = mutableListOf<JarInfo>()
        val natives = mutableListOf<NativeLibraryInfo>()
        val warnings = mutableListOf<String>()
        var totalFiles = 0
        var totalDirectories = 0
        var totalBytes = 0L

        fun visit(directory: DocumentFile, depth: Int, relativePath: String) {
            if (totalFiles >= MAX_FILES || totalDirectories >= MAX_DIRECTORIES) return
            if (depth > MAX_DEPTH) {
                warnings += "Some deeply nested folders were skipped."
                return
            }

            totalDirectories++
            val children = runCatching { directory.listFiles() }
                .getOrElse {
                    warnings += "Could not read a folder: ${directory.name ?: "unnamed"}."
                    return
                }

            for (child in children) {
                if (totalFiles >= MAX_FILES || totalDirectories >= MAX_DIRECTORIES) break

                val name = child.name ?: continue
                val childPath = if (relativePath.isEmpty()) name else "$relativePath/$name"

                if (child.isDirectory) {
                    visit(child, depth + 1, childPath)
                    continue
                }

                if (!child.isFile) continue
                totalFiles++
                val size = child.length().coerceAtLeast(0L)
                totalBytes = if (Long.MAX_VALUE - totalBytes < size) Long.MAX_VALUE else totalBytes + size

                when {
                    name.endsWith(".jar", ignoreCase = true) -> {
                        runCatching { inspectJar(context, child, name, childPath, size) }
                            .onSuccess(jars::add)
                            .onFailure {
                                warnings += "Could not inspect $childPath: ${it.message ?: "read error"}"
                            }
                    }
                    name.endsWith(".so", ignoreCase = true) -> {
                        natives += NativeLibraryInfo(
                            name = name,
                            relativePath = childPath,
                            sizeBytes = size,
                            detectedAbi = detectAbi(relativePath)
                        )
                    }
                }
            }
        }

        visit(root, 0, "")
        if (totalFiles >= MAX_FILES) warnings += "The scan reached the $MAX_FILES-file safety limit."
        if (totalDirectories >= MAX_DIRECTORIES) warnings += "The scan reached the $MAX_DIRECTORIES-folder safety limit."

        if (jars.none { it.name.equals("Necesse.jar", ignoreCase = true) }) {
            warnings += "Necesse.jar was not found at the selected location."
        }
        if (natives.isEmpty()) {
            warnings += "No native .so libraries were found in the selected folder."
        }

        PackageReport(
            rootName = root.name ?: "Selected folder",
            totalFiles = totalFiles,
            totalBytes = totalBytes,
            jars = jars.sortedBy { it.relativePath.lowercase() },
            nativeLibraries = natives.sortedBy { it.relativePath.lowercase() },
            warnings = warnings.distinct()
        )
    }

    private fun inspectJar(
        context: Context,
        file: DocumentFile,
        name: String,
        relativePath: String,
        size: Long
    ): JarInfo {
        val manifestBytes = ByteArray(MAX_MANIFEST_BYTES)
        var manifestSize = 0
        var entryCount = 0
        var uncompressedBytes = 0L
        val modules = mutableSetOf<String>()
        val buffer = ByteArray(16 * 1024)

        context.contentResolver.openInputStream(file.uri)?.use { raw ->
            ZipInputStream(raw).use { zip ->
                while (true) {
                    val entry = zip.nextEntry ?: break
                    entryCount++
                    check(entryCount <= MAX_JAR_ENTRIES) { "JAR entry safety limit reached." }

                    val entryName = entry.name
                    if (entryName.startsWith("org/lwjgl/")) {
                        val module = entryName.removePrefix("org/lwjgl/").substringBefore('/')
                        if (module.isNotBlank()) modules += module
                    }

                    val isManifest = entryName.equals("META-INF/MANIFEST.MF", ignoreCase = true)
                    while (true) {
                        val read = zip.read(buffer)
                        if (read <= 0) break
                        uncompressedBytes += read
                        check(uncompressedBytes <= MAX_JAR_UNCOMPRESSED_BYTES) {
                            "JAR uncompressed-data safety limit reached."
                        }
                        if (isManifest && manifestSize < manifestBytes.size) {
                            val copySize = minOf(read, manifestBytes.size - manifestSize)
                            buffer.copyInto(
                                destination = manifestBytes,
                                destinationOffset = manifestSize,
                                startIndex = 0,
                                endIndex = copySize
                            )
                            manifestSize += copySize
                        }
                    }
                    zip.closeEntry()
                }
            }
        } ?: error("Could not open the selected file.")

        val manifest = if (manifestSize > 0) {
            Manifest(ByteArrayInputStream(manifestBytes, 0, manifestSize))
        } else null
        val attributes = manifest?.mainAttributes

        return JarInfo(
            name = name,
            relativePath = relativePath,
            sizeBytes = size,
            title = attributes?.getValue("Implementation-Title"),
            version = attributes?.getValue("Implementation-Version")
                ?: attributes?.getValue("Bundle-Version"),
            mainClass = attributes?.getValue("Main-Class"),
            lwjglModules = modules
        )
    }

    internal fun detectAbi(relativeDirectoryPath: String): String {
        val segments = relativeDirectoryPath
            .split('/')
            .map { it.lowercase() }
            .toSet()

        return when {
            "arm64-v8a" in segments -> "arm64-v8a"
            "armeabi-v7a" in segments -> "armeabi-v7a"
            "x86_64" in segments -> "x86_64"
            "x86" in segments -> "x86"
            else -> "unknown"
        }
    }
}
