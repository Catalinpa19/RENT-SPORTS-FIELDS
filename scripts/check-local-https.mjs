import { readFileSync } from "node:fs";
import { request } from "node:https";
import assert from "node:assert/strict";

const ca = readFileSync(new URL("../artifacts/inspection/local/localhost.pem", import.meta.url));
function check(path, expected, data) {
  return new Promise((resolve, reject) => {
    const req = request({
      hostname: "localhost", port: 8443, family: 4, path, ca,
      method: data ? "POST" : "GET",
      headers: data ? { "Content-Type": "application/json" } : {},
    }, (response) => {
      let body = "";
      response.on("data", (chunk) => { body += chunk; });
      response.on("end", () => {
        console.log(req.method, path, response.statusCode);
        if (response.statusCode !== expected) return reject(new Error("Expected " + expected));
        resolve({headers: response.headers, body});
      });
    });
    req.on("error", reject);
    req.setTimeout(15000, () => req.destroy(new Error("Timeout")));
    req.end(data && JSON.stringify(data));
  });
}
const {headers,body} = await check("/", 200);
assert.match(body, /SportBook/);
for (const name of ["content-security-policy", "permissions-policy", "referrer-policy",
  "strict-transport-security", "x-content-type-options", "x-frame-options"]) {
  assert.ok(headers[name], "Missing " + name);
}
for (const path of ["/login", "/fields/1", "/api/Fields"]) await check(path, 200);
for (const path of ["/logs/", "/uploads/", "/bin/", "/obj/", "/.git/config",
  "/.env", "/appsettings.json", "/.htaccess"]) await check(path, 403);
await check("/api/Bookings", 401);
if (process.argv.includes("--real-widget")) {
  const invalid = await check("/api/Auth/login", 400, {
    email: "check@example.test", password: "invalid-test", captchaToken: "invalid-token"
  });
  assert.match(invalid.body, /CAPTCHA verification failed/);
}
