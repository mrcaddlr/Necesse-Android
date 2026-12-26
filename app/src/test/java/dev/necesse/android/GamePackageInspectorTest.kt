package dev.necesse.android

import org.junit.Assert.assertEquals
import org.junit.Test

class GamePackageInspectorTest {
    @Test
    fun detectsAbiFromExactPathSegment() {
        assertEquals("arm64-v8a", GamePackageInspector.detectAbi("lib/arm64-v8a"))
        assertEquals("armeabi-v7a", GamePackageInspector.detectAbi("native/armeabi-v7a"))
        assertEquals("x86_64", GamePackageInspector.detectAbi("jni/x86_64"))
        assertEquals("x86", GamePackageInspector.detectAbi("jni/x86"))
    }

    @Test
    fun doesNotMatchAbiAsSubstring() {
        assertEquals("unknown", GamePackageInspector.detectAbi("jni/not-arm64-v8a"))
        assertEquals("unknown", GamePackageInspector.detectAbi("jni/x86_64_backup"))
    }

    @Test
    fun abiMatchingIsCaseInsensitive() {
        assertEquals("arm64-v8a", GamePackageInspector.detectAbi("JNI/ARM64-V8A"))
    }
}
