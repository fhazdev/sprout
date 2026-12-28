package me.franciscoherrera.sprout

import java.io.IOException
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertThrows
import org.junit.Test

class SproutApiTest {
    @Test
    fun `reads the account`() {
        val body = """{"id":"1","email":"maya@example.com","displayName":"Maya Kern","isAppOwner":false}"""

        assertEquals(Account("Maya Kern"), SproutApi.parseAccount(body))
    }

    @Test
    fun `reads the lists in order`() {
        val body = """[{"name":"Weekly shop","openCount":6},{"name":"Movie night","openCount":4}]"""

        assertEquals(listOf(ListSummary("Weekly shop", 6), ListSummary("Movie night", 4)), SproutApi.parseLists(body))
    }

    @Test
    fun `reports an answer it cannot read as a failed request`() {
        assertThrows(IOException::class.java) { SproutApi.parseAccount("<html></html>") }
        assertThrows(IOException::class.java) { SproutApi.parseLists("{}") }
    }

    @Test
    fun `reads why a request was refused`() =
        assertEquals("not_approved", SproutApi.parseCode("""{"status":403,"code":"not_approved"}"""))

    @Test
    fun `copes with a refusal that has no reason`() {
        assertNull(SproutApi.parseCode("""{"message":"Unauthorized"}"""))
        assertNull(SproutApi.parseCode(""))
    }
}
