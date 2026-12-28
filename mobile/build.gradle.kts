buildscript {
    dependencies {
        // Android's own plugin brings an older Kotlin. This one must match the Compose plugin below.
        classpath(libs.kotlin.gradle.plugin)
    }
}

plugins {
    alias(libs.plugins.android.application) apply false
    alias(libs.plugins.compose.compiler) apply false
}
