plugins {
    alias(libs.plugins.android.application)
    alias(libs.plugins.compose.compiler)
}

android {
    namespace = "me.franciscoherrera.sprout"
    compileSdk {
        version = release(37) { minorApiLevel = 2 } // Compose needs at least 37.1
    }
    buildToolsVersion = "37.0.0"

    defaultConfig {
        // Only dev exists so far. Prod will be the same without ".dev", so that both can be installed.
        // Cognito sends people back to this ID. See infra/sign_in.tf.
        applicationId = "me.franciscoherrera.sprout.dev"
        minSdk = 26
        targetSdk = 37
        versionCode = 1
        versionName = "0.1.0"

        manifestPlaceholders["signInScheme"] = "me.franciscoherrera.sprout.dev"
        buildConfigField("String", "API_ADDRESS", "\"https://sprout-dev.franciscoherrera.me/api/v1\"")
    }

    buildFeatures {
        buildConfig = true
        compose = true
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
        isCoreLibraryDesugaringEnabled = true // Amplify needs it
    }
}

dependencies {
    coreLibraryDesugaring(libs.desugar)

    implementation(platform(libs.compose.bom))
    implementation(libs.activity.compose)
    implementation(libs.amplify.auth.cognito)
    implementation(libs.amplify.core.kotlin)
    implementation(libs.compose.material3)
    implementation(libs.coroutines.android)
    implementation(libs.lifecycle.viewmodel.compose)

    testImplementation(libs.json) // Android's own copy does nothing in unit tests
    testImplementation(libs.junit)
}
