import React, { useState } from "react";
import { Link, NavLink, useNavigate } from "react-router-dom";
import { Menu, X, LogOut, UserRound } from "lucide-react";
import { useAuth } from "../context/Auth";
import { demo } from "../services/api";
function Logo() {
  return (
    <Link className="logo" to="/">
      <svg width="37" height="37" viewBox="0 0 40 40" fill="currentColor">
        <path d="M1 22 13 3h10L11 22zm6 10L25 3h11L18 32zm12 5 12-19h9L28 37z" />
      </svg>
      SportBook
    </Link>
  );
}
export default function Layout({ children }) {
  const [open, toggle] = useState(false);
  const { user, update } = useAuth(),
    go = useNavigate();
  return (
    <>
      <header>
        <div
          className="wrap bar"
          onClick={(e) => {
            if (e.target.closest("a")) toggle(false);
          }}
        >
          <Logo />
          <button
            className="plain menu"
            aria-label="Meniu"
            aria-expanded={open}
            onClick={() => toggle(!open)}
          >
            {open ? <X /> : <Menu />}
          </button>
          <nav className={open ? "open" : ""}>
            <NavLink to="/">Acasă</NavLink>
            <NavLink to="/fields">Terenuri</NavLink>
            {(!user || user.role === "Customer") && (
              <NavLink to="/bookings">Rezervările mele</NavLink>
            )}
            {user?.role === "Owner" && (
              <>
                <NavLink end to="/owner">
                  Panou
                </NavLink>
                <NavLink to="/owner/fields">Terenurile mele</NavLink>
                <NavLink to="/owner/bookings">Rezervări</NavLink>
              </>
            )}
            {user?.role === "Admin" && (
              <NavLink to="/admin">Administrare</NavLink>
            )}
            <div className="account">
              {user ? (
                <>
                  <Link to="/profile">
                    <UserRound size={18} />
                    {user.firstName}
                  </Link>
                  <button
                    className="plain"
                    aria-label="Deconectare"
                    onClick={() => {
                      update(null);
                      toggle(false);
                      go("/");
                    }}
                  >
                    <LogOut size={19} />
                  </button>
                </>
              ) : (
                <>
                  <Link to="/login">Autentificare</Link>
                  <Link className="button" to="/register">
                    Creează cont
                  </Link>
                </>
              )}
            </div>
          </nav>
        </div>
      </header>
      <main className="wrap">{children}</main>
      <footer className="wrap row">
        <Logo />
        {demo && <span>Demo local · Date fictive</span>}
      </footer>
    </>
  );
}
