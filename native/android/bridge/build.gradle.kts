plugins {
    alias(libs.plugins.android.library)
    alias(libs.plugins.kotlin.android)
}

android {
    namespace = "com.bnotech.klaviyo.interop"
    compileSdk = 36

    defaultConfig {
        minSdk = 23
        consumerProguardFiles("consumer-rules.pro")
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions { jvmTarget = "17" }
}

dependencies {
    implementation(libs.klaviyo.analytics)
    implementation(libs.klaviyo.push.fcm)
    implementation(libs.klaviyo.forms)
    implementation(libs.klaviyo.location)
    compileOnly("com.google.firebase:firebase-messaging:23.4.0")
}
