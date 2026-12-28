package me.franciscoherrera.sprout

import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import org.json.JSONArray
import org.json.JSONException
import org.json.JSONObject

data class Account(val displayName: String)

data class ListSummary(val name: String, val openCount: Int)

/** The API refused a request. [code] says why, such as "not_approved". */
class RefusedException(val status: Int, val code: String?) : IOException("The API answered $status ${code.orEmpty()}")

/** Just enough of the API for the sign-in test. The real client will be generated from the OpenAPI document. */
object SproutApi {
    suspend fun signIn(token: String): Account = parseAccount(send("POST", "sign-in", token))

    suspend fun getLists(token: String): List<ListSummary> = parseLists(send("GET", "lists", token))

    internal fun parseAccount(body: String): Account = parse { Account(JSONObject(body).getString("displayName")) }

    internal fun parseLists(body: String): List<ListSummary> = parse {
        val lists = JSONArray(body)
        List(lists.length()) { index ->
            val list = lists.getJSONObject(index)
            ListSummary(list.getString("name"), list.getInt("openCount"))
        }
    }

    private inline fun <T> parse(read: () -> T): T = try {
        read()
    } catch (failure: JSONException) {
        throw IOException("The API sent an answer that the app cannot read.", failure)
    }

    /** API Gateway's own refusals have no code. */
    internal fun parseCode(body: String): String? = try {
        JSONObject(body).optString("code").ifEmpty { null }
    } catch (_: JSONException) {
        null
    }

    private suspend fun send(method: String, path: String, token: String): String = withContext(Dispatchers.IO) {
        val connection = URL("${BuildConfig.API_ADDRESS}/$path").openConnection() as HttpURLConnection
        try {
            connection.requestMethod = method
            connection.connectTimeout = 10_000
            connection.readTimeout = 35_000 // The API and the database may both be asleep
            connection.setRequestProperty("Authorization", "Bearer $token")
            connection.setRequestProperty("X-Sprout-Client", "android/${BuildConfig.VERSION_NAME}")

            val status = connection.responseCode
            val stream = if (status < 400) connection.inputStream else connection.errorStream
            val body = stream?.bufferedReader()?.use { it.readText() }.orEmpty()
            if (status >= 400) {
                throw RefusedException(status, parseCode(body))
            }
            body
        } finally {
            connection.disconnect()
        }
    }
}
