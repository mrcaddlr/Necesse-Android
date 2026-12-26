package dev.necesse.android

import android.content.Intent
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.platform.LocalContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            MaterialTheme {
                Surface(modifier = Modifier.fillMaxSize()) {
                    HomeScreen()
                }
            }
        }
    }
}

@Composable
private fun HomeScreen() {
    val context = LocalContext.current
    val scope = rememberCoroutineScope()
    var report by remember { mutableStateOf<PackageReport?>(null) }
    var isInspecting by remember { mutableStateOf(false) }
    var status by remember { mutableStateOf("Select your existing Necesse game folder to inspect its files.") }

    val folderPicker = rememberLauncherForActivityResult(
        contract = ActivityResultContracts.OpenDocumentTree()
    ) { uri ->
        if (uri != null) {
            runCatching {
                context.contentResolver.takePersistableUriPermission(
                    uri,
                    Intent.FLAG_GRANT_READ_URI_PERMISSION
                )
            }
            isInspecting = true
            status = "Inspecting game package…"
            report = null
            scope.launch {
                runCatching {
                    withContext(Dispatchers.IO) { GamePackageInspector.inspect(context, uri) }
                }.onSuccess {
                    report = it
                    status = if (it.hasNecesseJar) {
                        "Package inspection complete. Necesse.jar was found."
                    } else {
                        "Inspection complete, but Necesse.jar was not found."
                    }
                }.onFailure {
                    status = "Inspection failed: ${it.message ?: "unknown error"}"
                }
                isInspecting = false
            }
        }
    }

    LazyColumn(
        modifier = Modifier.fillMaxSize().padding(20.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp)
    ) {
        item {
            Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                Text(
                    text = "Necesse Android",
                    style = MaterialTheme.typography.headlineMedium,
                    fontWeight = FontWeight.Bold
                )
                Text(
                    text = "A native Android compatibility project",
                    style = MaterialTheme.typography.bodyLarge,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        }
        item {
            Card(colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surfaceContainer)) {
                Column(Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                    Text("Package inspector", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                    Text(status, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    Button(
                        onClick = { folderPicker.launch(null) },
                        enabled = !isInspecting,
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Text(if (isInspecting) "Inspecting…" else "Select game folder")
                    }
                    Text(
                        "The scan reads file names and JAR metadata locally. Game files are not uploaded.",
                        style = MaterialTheme.typography.bodySmall,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }
        }
        report?.let { packageReport ->
            item {
                Card {
                    Column(Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                        Text(packageReport.rootName, style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.SemiBold)
                        Text("${packageReport.totalFiles} files · ${formatBytes(packageReport.totalBytes)}")
                        Text("${packageReport.jars.size} JARs · ${packageReport.nativeLibraries.size} native libraries")
                        Text(
                            if (packageReport.hasNecesseJar) "Necesse.jar detected" else "Necesse.jar missing",
                            color = if (packageReport.hasNecesseJar) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.error
                        )
                        if (packageReport.lwjglModules.isNotEmpty()) {
                            Text("LWJGL modules: ${packageReport.lwjglModules.joinToString()}")
                        }
                    }
                }
            }
            if (packageReport.warnings.isNotEmpty()) {
                item {
                    Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Text("Notes", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                        packageReport.warnings.forEach { Text("• $it", color = MaterialTheme.colorScheme.onSurfaceVariant) }
                    }
                }
            }
            item {
                Text("JAR inventory", style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.SemiBold)
            }
            items(packageReport.jars, key = { it.relativePath }) { jar ->
                Card(colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surfaceContainerLow)) {
                    Column(Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Text(jar.name, fontWeight = FontWeight.SemiBold)
                        Text(
                            listOfNotNull(jar.title, jar.version?.let { "v$it" }, formatBytes(jar.sizeBytes))
                                .joinToString(" · "),
                            style = MaterialTheme.typography.bodySmall,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                        if (jar.relativePath != jar.name) {
                            Text(jar.relativePath, style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                        }
                        if (jar.lwjglModules.isNotEmpty()) {
                            Text("LWJGL: ${jar.lwjglModules.joinToString()}", style = MaterialTheme.typography.bodySmall)
                        }
                    }
                }
            }
            item {
                Text("Native libraries", style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.SemiBold)
            }
            items(packageReport.nativeLibraries, key = { it.relativePath }) { native ->
                Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
                    Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                        Text(native.name, modifier = Modifier.weight(1f), style = MaterialTheme.typography.bodyMedium)
                        Text(native.detectedAbi, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                    Text(native.relativePath, style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
            }
        }
        item {
            Spacer(Modifier.height(8.dp))
            OutlinedButton(onClick = { report = null; status = "Select your existing Necesse game folder to inspect its files." }) {
                Text("Clear report")
            }
        }
    }
}

private fun formatBytes(bytes: Long): String = when {
    bytes >= 1_073_741_824L -> "${"%.2f".format(bytes / 1_073_741_824.0)} GB"
    bytes >= 1_048_576L -> "${"%.1f".format(bytes / 1_048_576.0)} MB"
    bytes >= 1_024L -> "${"%.1f".format(bytes / 1_024.0)} KB"
    else -> "$bytes B"
}
