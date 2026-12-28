package me.franciscoherrera.sprout

import android.app.Activity
import android.content.Context
import com.amplifyframework.auth.AuthException
import com.amplifyframework.auth.AuthProvider
import com.amplifyframework.auth.cognito.AWSCognitoAuthPlugin
import com.amplifyframework.auth.cognito.AWSCognitoAuthSession
import com.amplifyframework.auth.cognito.exceptions.service.UserCancelledException
import com.amplifyframework.auth.cognito.result.AWSCognitoAuthSignOutResult
import com.amplifyframework.auth.exceptions.UnknownException
import com.amplifyframework.core.configuration.AmplifyOutputs
import com.amplifyframework.kotlin.core.Amplify

/** Signing in or out did not work. */
class SignInException(cause: Exception) : Exception(cause.message, cause)

/** The only code that knows about Cognito, so that it can be swapped for Android's own account picker. */
object CognitoSignIn {
    fun configure(context: Context) {
        Amplify.addPlugin(AWSCognitoAuthPlugin())
        Amplify.configure(AmplifyOutputs(R.raw.amplify_outputs), context)
    }

    /** Opens Google in a browser tab, and returns when the person comes back. False if they cancelled. */
    suspend fun signIn(activity: Activity): Boolean = translateFailures {
        try {
            Amplify.Auth.signInWithSocialWebUI(AuthProvider.google(), activity)
            true
        } catch (_: UserCancelledException) {
            false
        }
    }

    /** The token for the API, renewed if it is out of date. Null if nobody is signed in. */
    suspend fun accessToken(): String? = translateFailures {
        val session = Amplify.Auth.fetchAuthSession() as AWSCognitoAuthSession
        if (!session.isSignedIn) {
            return null
        }

        val tokens = session.userPoolTokensResult
        tokens.value?.accessToken ?: throw tokens.error ?: UnknownException("Cognito sent no access token.")
    }

    /** Opens the browser for a moment, to sign out of Cognito there too. */
    suspend fun signOut() = translateFailures {
        val result = Amplify.Auth.signOut()
        if (result is AWSCognitoAuthSignOutResult.FailedSignOut) {
            throw result.exception
        }
    }

    private inline fun <T> translateFailures(action: () -> T): T = try {
        action()
    } catch (failure: AuthException) {
        throw SignInException(failure)
    }
}
