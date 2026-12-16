# SportBook frontend

Run `npm ci` and `npm run dev` from this folder with Node 22.12+ or 24+. Open the URL printed by Vite.

Development defaults to a local demo. On **Autentificare**, select Client, Proprietar or Administrator. Use fictitious data only. Registration and changes are stored in the current tab's session storage. Close the tab to reset the demo.

## API connection

Create `.env.local` here and restart Vite.

```dotenv
VITE_DEMO=false
VITE_API_URL=http://localhost:5271
VITE_INCLUDE_CUSTOMER_ID=false
```

Vite proxies /api in development. Production builds default to same-origin /api unless VITE_API_URL is set. Configure CORS for a separate origin and rewrite SPA routes to index.html. VITE variables are public. Keep secrets on the server.

The default booking payload uses fieldId, startsAt, endsAt and notes. Dates are entered in browser local time and sent in UTC. Set VITE_INCLUDE_CUSTOMER_ID=true for the current CreateBookingDto if required. The server must validate identity from the JWT, check ownership and roles, and restrict returned records. Client-side filtering only controls presentation.

Field writes use numeric SportType values matching the current ASP.NET configuration. Field reads use sport names. Bookings accept numeric or named status values. Currency is RON. Admin user listing is isolated in src/services/adminService.js until an endpoint exists. Only cancellation is supported for booking changes.

## Checks

- `npm test` runs domain tests.
- `npx playwright test` runs browser tests on ports 5182 and 5183 with Edge. Set BROWSER_CHANNEL=chromium and install Playwright Chromium to use that browser instead. API responses are intercepted for the API test.
- `npm run build` creates dist.

## Artwork

The built-in image generation tool created public/sport.png for the carousel and sport illustrations. These are representative images. Generation prompt follows.

Create one photographic atlas for sports website, landscape 3:2, six equal rectangular photos in exact 2 columns x 3 rows grid, edge to edge no gaps no margins no text. High-end realistic editorial photography, sunny European sports clubs, strong shadows, saturated colors. Top left: cinematic overhead diagonal view of a single athletic adult male tennis player wearing white serving on a deep green tennis court with white lines, long shadow, player near center. Top right: lush green outdoor artificial football pitch white goal trees. Middle left: terracotta orange clay tennis court with net, trees. Middle right: blue glass walled padel court outdoors. Bottom left: indoor basketball court polished wood hoop. Bottom right: beach volleyball sand court net blue sky. No people except first frame.
