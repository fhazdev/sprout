package me.franciscoherrera.sprout

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.LocalActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Text
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import androidx.lifecycle.viewmodel.compose.viewModel

private val colors = lightColorScheme(
    primary = Color(0xFFC67139),
    background = Color(0xFFF5EAD8),
    onBackground = Color(0xFF201E1D),
)

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContent {
            MaterialTheme(colorScheme = colors) {
                SignInTestScreen()
            }
        }
    }
}

/** Not a real screen. It only shows whether signing in works, and is replaced in milestone 5. */
@Composable
private fun SignInTestScreen(viewModel: SignInTestViewModel = viewModel()) {
    val state by viewModel.state.collectAsState()
    val activity = LocalActivity.current

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(MaterialTheme.colorScheme.background)
            .safeDrawingPadding()
            .verticalScroll(rememberScrollState())
            .padding(24.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
    ) {
        Text(stringResource(R.string.title), style = MaterialTheme.typography.headlineSmall)

        when (val current = state) {
            SignInTestState.Loading -> CircularProgressIndicator()

            SignInTestState.SignedOut -> Button(
                onClick = { activity?.let(viewModel::signIn) },
                modifier = Modifier.fillMaxWidth().heightIn(min = 52.dp),
            ) {
                Text(stringResource(R.string.sign_in))
            }

            SignInTestState.NotApproved -> {
                Text(stringResource(R.string.not_approved))
                SignOutButton(viewModel::signOut)
            }

            is SignInTestState.SignedIn -> {
                Text(stringResource(R.string.signed_in_as, current.name))
                current.lists.forEach { list ->
                    Text(stringResource(R.string.open_items, list.name, list.openCount))
                }
                SignOutButton(viewModel::signOut)
            }

            is SignInTestState.Failed -> {
                Text(stringResource(R.string.failed, current.reason))
                Button(onClick = { viewModel.load() }) {
                    Text(stringResource(R.string.try_again))
                }
                SignOutButton(viewModel::signOut)
            }
        }
    }
}

@Composable
private fun SignOutButton(onClick: () -> Unit) {
    OutlinedButton(onClick = onClick) {
        Text(stringResource(R.string.sign_out))
    }
}
