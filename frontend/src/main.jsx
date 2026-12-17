import { HashRouter } from "react-router-dom";
import React from "react";
import { createRoot } from "react-dom/client";
import {
  BrowserRouter,
  Routes,
  Route,
  Link,
  useLocation,
} from "react-router-dom";
import { AuthProvider, Guard } from "./context/Auth";
import Layout from "./components/Layout";
import { Explore } from "./pages/Explore";
import { Details } from "./pages/Details";
import { Account, Profile } from "./pages/Account";
import { Dashboard, MyFields, Bookings } from "./pages/Management";
import "@fontsource-variable/manrope";
import "./styles/base.css";
import "./styles/explore.css";
const restricted = [
  ["/profile", null, Profile],
  ["/bookings", "Customer", Bookings],
  ["/owner", "Owner", Dashboard],
  ["/owner/fields", "Owner", MyFields],
  ["/owner/bookings", "Owner", Bookings],
  ["/admin", "Admin", Dashboard],
  ["/admin/fields", "Admin", MyFields],
  ["/admin/bookings", "Admin", Bookings],
];
function App() {
  const { pathname } = useLocation();
  React.useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);
  return (
    <Layout>
      <Routes key={pathname}>
        <Route path="/" element={<Explore home />} />
        <Route path="/fields" element={<Explore />} />
        <Route path="/fields/:id" element={<Details />} />
        <Route path="/login" element={<Account />} />
        <Route path="/register" element={<Account register />} />
        {restricted.map(([path, role, Page]) => (
          <Route
            key={path}
            path={path}
            element={
              <Guard role={role}>
                <Page />
              </Guard>
            }
          />
        ))}
        <Route
          path="*"
          element={<Link to="/">Pagina nu există. Înapoi acasă</Link>}
        />
      </Routes>
    </Layout>
  );
}
const Router = import.meta.env.MODE === "pages" ? HashRouter : BrowserRouter;
createRoot(document.getElementById("root")).render(
  <Router>
    <AuthProvider>
      <App />
    </AuthProvider>
  </Router>,
);
