import React, { createContext, useState, useContext, useEffect } from "react";
import { useNavigate, useLocation, Navigate, Link } from "react-router-dom";
import { key, session } from "../services/api";
const AuthContext = createContext(null);
export const useAuth = () => useContext(AuthContext);
export function AuthProvider({ children }) {
  const [user, set] = useState(session);
  const go = useNavigate();
  function update(next) {
    if (next) {
      if (!next.token || !(Date.parse(next.expiresAt) > Date.now()))
        throw Error("Sesiune invalidă.");
      sessionStorage.setItem(key, JSON.stringify(next));
    } else sessionStorage.removeItem(key);
    set(next);
  }
  useEffect(() => {
    if (!user) return;
    let timer;
    function expire() {
      update(null);
      go("/login", { replace: true, state: { expired: true } });
    }
    function check() {
      const ms = Date.parse(user.expiresAt) - Date.now();
      if (ms <= 0) expire();
      else timer = setTimeout(check, Math.min(ms, 2147483647));
    }
    check();
    window.addEventListener("expired", expire);
    return () => {
      clearTimeout(timer);
      window.removeEventListener("expired", expire);
    };
  }, [user, go]);
  return (
    <AuthContext.Provider value={{ user, update }}>
      {children}
    </AuthContext.Provider>
  );
}
export function Guard({ role, children }) {
  const { user } = useAuth(),
    location = useLocation();
  if (!user)
    return <Navigate replace to="/login" state={{ from: location.pathname }} />;
  if (role && role !== user.role)
    return (
      <p>
        Acces restricționat. <Link to="/">Acasă</Link>
      </p>
    );
  return children;
}
