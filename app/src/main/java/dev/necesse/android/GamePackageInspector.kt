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
    val sizeBytes: Long,
    val title: String?,
    val version: String?,
    val mainClass: String?,
    val lwjglModules: Set<String>
)

data class NativeLibraryInfo(
    val name: String,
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
    private const val MAX_MANIFEST_BYTES = 1_048_576

    suspend fun inspect(context: Context, treeUri: Uri): PackageReport = withContext(Dispatchers.IO) {
        val root = DocumentFile.fromTreeUri(context, treeUri)
            ?: error("The selected folder is no longer available.")

        val jars = mutableListOf<JarInfo>()
        val natives = mutableListOf<NativeLibraryInfo>()
        val warnings = mutableListOf<String>()
        var totalFiles = 0
        var totalBytes = 0L

        fun visit(directory: DocumentFile, depth: Int, relativePath: String) {
            if (depth > MAX_DEPTH) {
                warnings += "Some deeply nested folders were skipped."
                return
            }

            val children = runCatching { directory.listFiles() }
                .getOrElse {
                    warnings += "Could not read a folder: ${directory.name ?: "unnamed"}."
                    return
                }

            for (child in children) {
                if (totalFiles >= MAX_FILES) {
                    warnings += "The scan reached the $MAX_FILES-file safety limit."
                    return
                }

                if (child.isDirectory) {
                    visit(child, depth + 1, if (relativePath.isEmpty()) child.name.orEmpty() else "$relativePath/${child.name.orEmpty()}")
                    continue
                }

                if (!child.isFile) continue
                totalFiles++
                val name = child.name ?: continue
                val size = child.length().coerceAtLeast(0L)
                totalBytes += size

                when {
                    name.endsWith(".jar", ignoreCase = true) -> {
                        runCatching { inspectJar(context, child, name, size) }
                            .onSuccess(jars::add)
                            .onFailure { warnings += "Could not inspect $name: ${it.message ?: "read error"}" }
                    }
                    name.endsWith(".so", ignoreCase = true) -> {
                        natives += NativeLibraryInfo(name, size, detectAbi(relativePath))
                    }
                }
            }
        }

        visit(root, 0, "")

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
            jars = jars.sortedBy { it.name.lowercase() },
            nativeLibraries = natives.sortedBy { it.name.lowercase() },
            warnings = warnings.distinct()
        )
    }

    private fun inspectJar(context: Context, file: DocumentFile, name: String, size: Long): JarInfo {
        val manifestBytes = ByteArray(MAX_MANIFEST_BYTES)
        var manifestSize = 0
        val modules = mutableSetOf<String>()

        context.contentResolver.openInputStream(file.uri)?.use { raw ->
            ZipInputStream(raw).use { zip ->
                while (true) {
                    val entry = zip.nextEntry ?: break
                    val entryName = entry.name
                    if (entryName.startsWith("org/lwjgl/")) {
                        val module = entryName.removePrefix("org/lwjgl/").substringBefore('/')
                        if (module.isNotBlank()) modules += module
                    }
                    if (entryName.equals("META-INF/MANIFEST.MF", ignoreCase = true)) {
                        while (manifestSize < manifestBytes.size) {
                            val read = zip.read(manifestBytes, manifestSize, manifestBytes.size - manifestSize)
                            if (read <= 0) break
                            manifestSize += read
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
            sizeBytes = size,
            title = attributes?.getValue("Implementation-Title"),
            version = attributes?.getValue("Implementation-Version")
                ?: attributes?.getValue("Bundle-Version"),
            mainClass = attributes?.getValue("Main-Class"),
            lwjglModules = modules
        )
    }

    private fun detectAbi(uri: String): String = when {
        "arm64-v8a" in uri -> "arm64-v8a"
        "armeabi-v7a" in uri -> "armeabi-v7a"
        "x86_64" in uri -> "x86_64"
        "x86" in uri -> "x86"
        else -> "unknown / path not encoded"
    }
}
