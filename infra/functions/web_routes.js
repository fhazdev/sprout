// Serves the web app for its own routes, such as /lists/123. Real files always have a dot in their name.
function handler(event) {
  var request = event.request
  if (!request.uri.includes('.')) {
    request.uri = '/index.html'
  }
  return request
}
