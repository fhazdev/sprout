package me.franciscoherrera.sprout

import android.app.Application

class SproutApp : Application() {
    override fun onCreate() {
        super.onCreate()
        CognitoSignIn.configure(this)
    }
}
