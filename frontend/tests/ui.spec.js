import { test, expect } from "@playwright/test";
test("owner application, approval and sign-in with the new role", async ({
  page: p,
}) => {
  p.on("dialog", (dialog) => dialog.accept());
  await p.goto("/register");
  await p.getByLabel("Tip de cont").selectOption("owner");
  for (const [name, value] of Object.entries({
    firstName: "Test",
    lastName: "Owner",
    email: "new@example.test",
    password: "example123",
  }))
    await p.locator("[name=" + name + "]").fill(value);
  await p.locator("form button").click();
  await expect(p.getByRole("status")).toContainText("așteaptă aprobarea");
  await p.getByLabel("Deconectare").click();
  await p.goto("/login");
  await p.getByRole("button", { name: "Administrator" }).click();
  const row = p.locator("tr").filter({ hasText: "new@example.test" });
  await row.getByText("Aprobă", { exact: true }).click();
  await expect(row.locator("select")).toHaveValue("Owner");
  await p.getByLabel("Deconectare").click();
  await p.goto("/login");
  await p.locator("[name=email]").fill("new@example.test");
  await p.locator("[name=password]").fill("example123");
  await p.locator("form button").click();
  await expect(
    p.getByRole("heading", { name: "Panou proprietar" }),
  ).toBeVisible();
});
test("mobile search, registration, booking, conflict and cancellation", async ({
  page: p,
}) => {
  await p.setViewportSize({ width: 390, height: 844 });
  await p.goto("/");
  await p.locator("[name=sport]").selectOption("Tennis");
  await p.locator("[name=location]").fill("Bucuresti");
  await p.locator("form button").click();
  await expect(p.locator(".card")).toHaveCount(1);
  await p.locator(".card").click();
  await p.locator("aside a").click();
  await p.locator("main a").click();
  for (const [name, value] of Object.entries({
    firstName: "Test",
    lastName: "User",
    email: "test@example.test",
    password: "example123",
  }))
    await p.locator("[name=" + name + "]").fill(value);
  await p.locator("form button").click();
  async function reserve() {
    await p.locator("[name=date]").fill("2099-12-01");
    await p.locator("form button").click();
  }
  await reserve();
  await expect(p.getByText(/Rezervarea a fost trimisă/)).toBeVisible();
  await p.goto("/fields/2");
  await p.locator("[name=date]").fill("2099-12-01");
  await expect(p.getByRole("alert")).toContainText("ocupat");
  await expect(
    p.locator(".slots button").filter({ hasText: "18:00" }),
  ).toBeDisabled();
  await p.goto("/bookings");
  p.on("dialog", (d) => d.accept());
  await p.getByText("Anulează", { exact: true }).click();
  await expect(p.getByText("Anulată", { exact: true }).last()).toBeVisible();
  await p.goto("/fields/2");
  await p.locator("[name=date]").fill("2099-12-01");
  await expect(
    p.locator(".slots button").filter({ hasText: "18:00" }),
  ).toBeEnabled();
  await p.goto("/admin");
  await expect(p.getByText(/Acces restricționat/)).toBeVisible();
});
test("owner adds, updates and removes a field", async ({ page: p }) => {
  await p.goto("/login");
  await p.getByText("Proprietar", { exact: true }).click();
  await p.getByText("Gestionează terenuri").click();
  await p.getByText("Adaugă teren").click();
  for (const [name, value] of Object.entries({
    name: "Test Arena",
    location: "Iași",
    pricePerHour: "87",
  }))
    await p.locator("[name=" + name + "]").fill(value);
  await p.getByText("Salvează").click();
  const row = p.locator(".panel").filter({ hasText: "Test Arena" });
  await row.getByText("Editează").click();
  await p.locator("[name=pricePerHour]").fill("95");
  await p.getByText("Salvează").click();
  await expect(row).toContainText("95 lei");
  p.on("dialog", (d) => d.accept());
  await row.getByText("Șterge").click();
  await expect(p.getByText("Teren șters.")).toBeVisible();
});
test("admin directory", async ({ page: p }) => {
  await p.goto("/login");
  await p.getByText("Administrator", { exact: true }).click();
  await p.getByRole("searchbox").fill("owner");
  await expect(p.locator("tbody tr")).toHaveCount(1);
});
test("API login, bearer, booking payload, conflict and expired session", async ({
  page: p,
}) => {
  let request;
  await p.route("https://challenges.cloudflare.com/**", (route) =>
    route.fulfill({
      contentType: "application/javascript",
      body: `window.turnstile={render(el,config){el.innerHTML='<input type="hidden" name="'+config["response-field-name"]+'" value="test-token">';return 1},remove(){}}`,
    }),
  );

  await p.route("**/api/**", (route) => {
    const req = route.request();
    if (req.url().includes("/Bookings/availability?"))
      return route.fulfill({ json: [] });
    if (
      req.url().endsWith("/Auth/login") &&
      req.postDataJSON().captchaToken === "test-token"
    )
      return route.fulfill({
        json: {
          role: "Customer",
          userId: 42,
          token: "sample",
          expiresAt: new Date(Date.now() + 60000).toISOString(),
        },
      });
    if (req.url().endsWith("/Fields/1"))
      return route.fulfill({
        json: {
          id: 1,
          name: "Arena",
          sport: "Football",
          pricePerHour: 10,
          location: "Cluj",
        },
      });
    if (req.method() === "POST") {
      request = req;
      return route.fulfill({ status: 409 });
    }
    return route.fulfill({ status: 401 });
  });
  await p.goto("http://localhost:5183/fields/1");
  await p.locator("aside a").click();
  await p.locator("[name=email]").fill("test@example.test");
  await p.locator("[name=captchaToken]").waitFor({ state: "attached" });
  await p.locator("[name=password]").fill("example123");
  await p.locator("form button").click();
  await p.locator("[name=date]").fill("2099-12-01");
  await p.locator("form button").click();
  await expect(p.getByRole("alert")).toContainText("ocupat");
  expect(request.headers().authorization).toBe("Bearer sample");
  expect(Object.keys(request.postDataJSON()).sort()).toEqual([
    "endsAt",
    "fieldId",
    "notes",
    "startsAt",
  ]);
  await p.locator('nav a[href="/bookings"]').click();
  await expect(p).toHaveURL(/login/);
});
