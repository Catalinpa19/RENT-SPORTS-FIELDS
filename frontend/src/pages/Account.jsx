import { Captcha } from "../components/Captcha";
import React from "react";
import { Link, useLocation, Navigate } from "react-router-dom";
import { roles } from "../domain";
import { useAuth } from "../context/Auth";
import { authService } from "../services/authService";
import { demo } from "../services/api";
import { Data, useAction } from "../hooks/data";
export function Account({ register }) {
  const { user, update } = useAuth(),
    { state } = useLocation();
  const { run, busy, message } = useAction();
  const [reset, refresh] = React.useState(0);
  const [owner, chooseOwner] = React.useState(false);
  if (user)
    return (
      <Navigate
        to={
          { Admin: "/admin", Owner: "/owner" }[user.role] ||
          (register && user.ownerRequest === "Pending" && "/profile") ||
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
    if (register) data.requestOwner = owner;
    run(async () => {
      if (!demo && !data.captchaToken)
        throw Error("Finalizează verificarea CAPTCHA.");
      try {
        finish(await authService[register ? "register" : "login"](data));
      } catch (error) {
        refresh((i) => i + 1);
        throw error;
      }
    });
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
              Tip de cont
              <select
                value={owner ? "owner" : "client"}
                onChange={(e) => chooseOwner(e.target.value === "owner")}
              >
                <option value="client">Client · Rezerv terenuri</option>
                <option value="owner">Proprietar · Solicit aprobare</option>
              </select>
            </label>
            {owner && (
              <small>
                Ai acces de client până când administratorul îți aprobă cererea.
                După aprobare, autentifică-te din nou.
              </small>
            )}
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
        {!demo && <Captcha key={reset} />}
        {message}
        <button disabled={busy}>
          {register
            ? owner
              ? "Creează cont și trimite cererea"
              : "Creează cont"
            : "Intră în cont"}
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
  const { run, busy, message } = useAction();
  return (
    <section className="panel narrow">
      <h1>Profilul meu</h1>
      <h2>
        {user.firstName} {user.lastName}
      </h2>
      <p>{user.email}</p>
      <strong>{roles[user.role]}</strong>
      {user.role === "Customer" ? (
        <>
          <p>
            <Link className="button" to="/fields">
              Rezervă un teren
            </Link>
          </p>
          <h3>Vrei să oferi terenuri spre închiriere?</h3>
          {demo && user.userId <= 3 ? (
            <p>
              Acest cont demonstrativ are rol fix. Pentru a solicita aprobarea,
              deconectează-te și creează un cont nou.
            </p>
          ) : (
            <Data load={() => authService.requestStatus(user.userId)}>
              {(data, reload) =>
                data.ownerRequest === "Pending" ? (
                  <>
                    <p role="status">
                      Cererea de proprietar așteaptă aprobarea
                      administratorului. După aprobare, autentifică-te din nou.
                    </p>
                    <button className="light" onClick={reload}>
                      Verifică cererea
                    </button>
                  </>
                ) : (
                  <>
                    {data.ownerRequest === "Rejected" && (
                      <p>
                        Cererea a fost respinsă. Poți trimite o nouă solicitare.
                      </p>
                    )}
                    <button
                      disabled={busy}
                      onClick={() =>
                        run(async () => {
                          await authService.requestOwner();
                          reload();
                        })
                      }
                    >
                      Solicită cont de proprietar
                    </button>
                  </>
                )
              }
            </Data>
          )}
          {message}
        </>
      ) : (
        <p>
          <Link to={user.role === "Admin" ? "/admin" : "/owner"}>
            Deschide panoul de administrare
          </Link>
        </p>
      )}
    </section>
  );
}
