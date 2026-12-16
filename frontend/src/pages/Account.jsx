import React from "react";
import { Link, useLocation, Navigate } from "react-router-dom";
import { roles } from "../domain";
import { useAuth } from "../context/Auth";
import { authService } from "../services/authService";
import { demo } from "../services/api";
import { useAction } from "../hooks/data";
export function Account({ register }) {
  const { user, update } = useAuth(),
    { state } = useLocation();
  const { run, busy, message } = useAction();
  if (user)
    return (
      <Navigate
        to={
          { Admin: "/admin", Owner: "/owner" }[user.role] ||
          state?.from ||
          "/fields"
        }
        replace
      />
    );
  function finish(data) {
    update(data);
  }
  function submit(e) {
    e.preventDefault();
    const data = Object.fromEntries(new FormData(e.target));
    run(async () =>
      finish(await authService[register ? "register" : "login"](data)),
    );
  }
  return (
    <div className="panel narrow">
      <h1>{register ? "Creează cont" : "Autentificare"}</h1>
      {state?.expired && (
        <p role="alert">Sesiunea a expirat. Autentifică-te din nou.</p>
      )}
      {demo && <p>Demo local. Folosește doar date fictive.</p>}
      <form onSubmit={submit}>
        {register && (
          <>
            <label>
              Prenume
              <input
                name="firstName"
                required
                minLength={2}
                maxLength={50}
                pattern=".*\S.*"
              />
            </label>
            <label>
              Nume
              <input
                name="lastName"
                required
                minLength={2}
                maxLength={50}
                pattern=".*\S.*"
              />
            </label>
          </>
        )}
        <label>
          Email
          <input type="email" name="email" required autoComplete="email" />
        </label>
        <label>
          Parolă
          <input
            type="password"
            name="password"
            required
            minLength={register ? 8 : 1}
            placeholder={register ? "Minimum 8 caractere" : ""}
            autoComplete={register ? "new-password" : "current-password"}
          />
        </label>
        {message}
        <button disabled={busy}>
          {register ? "Creează cont" : "Intră în cont"}
        </button>
      </form>
      <p>
        <Link to={register ? "/login" : "/register"} state={state}>
          {register
            ? "Ai cont? Autentifică-te"
            : "Nu ai cont? Înregistrează-te"}
        </Link>
      </p>
      {demo && !register && (
        <>
          <h3>Testează un rol</h3>
          <div className="actions">
            {Object.entries(roles).map(([key, title]) => (
              <button
                className="light"
                key={key}
                onClick={() => finish(authService.preview(key))}
              >
                {title}
              </button>
            ))}
          </div>
        </>
      )}
    </div>
  );
}
export function Profile() {
  const { user } = useAuth();
  return (
    <section className="panel narrow">
      <h1>Profilul meu</h1>
      <h2>
        {user.firstName} {user.lastName}
      </h2>
      <p>{user.email}</p>
      <strong>{roles[user.role]}</strong>
    </section>
  );
}
