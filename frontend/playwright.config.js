export default {
  testMatch: "**/*.spec.js",
  timeout: 20000,
  use: {
    channel: process.env.BROWSER_CHANNEL || "msedge",
    baseURL: "http://localhost:5182",
  },
  webServer: [
    {
      command: "npm run dev -- --port 5182 --strictPort",
      reuseExistingServer: true,
      port: 5182,
      env: { VITE_DEMO: "true" },
    },
    {
      command: "npm run dev -- --port 5183 --strictPort",
      reuseExistingServer: true,
      port: 5183,
      env: { VITE_DEMO: "false", VITE_TURNSTILE_SITE_KEY: "mock" },
    },
  ],
};
