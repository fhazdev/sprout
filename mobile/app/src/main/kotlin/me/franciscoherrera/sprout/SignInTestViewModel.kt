package me.franciscoherrera.sprout

import android.app.Activity
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.amplifyframework.auth.AuthException
import com.amplifyframework.auth.cognito.exceptions.service.UserCancelledException
import java.io.IOException
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

sealed interface SignInTestState {
    data object Loading : SignInTestState

    data object SignedOut : SignInTestState

    data object NotApproved : SignInTestState

    data class SignedIn(val name: String, val lists: List<ListSummary>) : SignInTestState

    data class Failed(val reason: String) : SignInTestState
}

class SignInTestViewModel : ViewModel() {
    private val _state = MutableStateFlow<SignInTestState>(SignInTestState.Loading)
    val state: StateFlow<SignInTestState> = _state.asStateFlow()

    init {
        load()
    }

    fun load() = run { loadLists() }

    fun signIn(activity: Activity) = run {
        try {
            CognitoSignIn.signIn(activity)
            loadLists()
        } catch (_: UserCancelledException) {
            SignInTestState.SignedOut
        }
    }

    fun signOut() = run {
        CognitoSignIn.signOut()
        SignInTestState.SignedOut
    }

    private suspend fun loadLists(): SignInTestState {
        val token = CognitoSignIn.accessToken() ?: return SignInTestState.SignedOut
        return try {
            val account = SproutApi.signIn(token)
            SignInTestState.SignedIn(account.displayName, SproutApi.getLists(token))
        } catch (refused: RefusedException) {
            if (refused.code == "not_approved") SignInTestState.NotApproved else throw refused
        }
    }

    private fun run(action: suspend () -> SignInTestState) {
        _state.value = SignInTestState.Loading
        viewModelScope.launch {
            _state.value = try {
                action()
            } catch (failure: AuthException) {
                SignInTestState.Failed(failure.message.orEmpty())
            } catch (failure: IOException) {
                SignInTestState.Failed(failure.message.orEmpty())
            }
        }
    }
}
