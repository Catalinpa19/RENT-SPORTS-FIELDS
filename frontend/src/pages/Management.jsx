import React, { useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { Data, useAction } from "../hooks/data";
import { useAuth } from "../context/Auth";
import { fieldService } from "../services/fieldService";
import { bookingService } from "../services/bookingService";
import { adminService } from "../services/adminService";
import { money, roles, sports, statuses, visibleBookings } from "../domain";
const inventory = () => Promise.all([fieldService.all(), bookingService.all()]);
function BookingRows({ items, fields, reload, notify }) {
  const { run, busy, message } = useAction();
  const [filter, set] = useState("");
  const shown = items.filter((b) => !filter || b.status === filter);
  function cancel(id) {
    if (confirm("Anulezi rezervarea?"))
      run(async () => {
        await bookingService.cancel(id);
        notify("Rezervare anulată.");
        reload();
      });
  }
  return (
    <>
      <select
        aria-label="Stare"
        className="filter"
        value={filter}
        onChange={(e) => set(e.target.value)}
      >
        <option value="">Toate rezervările</option>
        {Object.entries(statuses).map(([v, s]) => (
          <option key={v} value={v}>
            {s}
          </option>
        ))}
      </select>
      {message}
      {shown.length === 0 && <p>Nu există rezervări.</p>}
      {shown.map((b) => (
        <div className="row panel" key={b.id}>
          <div>
            <h3>
              {fields.find((f) => f.id === b.fieldId)?.name ||
                "Teren #" + b.fieldId}
            </h3>
            {new Date(b.startsAt).toLocaleString("ro-RO", {
              dateStyle: "medium",
              timeStyle: "short",
            })}{" "}
            –{" "}
            {new Date(b.endsAt).toLocaleString("ro-RO", { timeStyle: "short" })}
            {b.notes && <p>{b.notes}</p>}
          </div>
          <strong>{statuses[b.status]}</strong>
          {b.status !== "Cancelled" && Date.parse(b.startsAt) > Date.now() && (
            <button
              className="light"
              disabled={busy}
              onClick={() => cancel(b.id)}
            >
              Anulează
            </button>
          )}
        </div>
      ))}
    </>
  );
}
export function Bookings() {
  const { user } = useAuth(),
    { state } = useLocation();
  const [notice, notify] = useState(state?.notice);
  return (
    <>
      <h1>
        {user.role === "Customer" ? "Rezervările mele" : "Gestionare rezervări"}
      </h1>
      {notice && <p role="status">{notice}</p>}
      <Data load={inventory}>
        {([fields, bookings], reload) => (
          <BookingRows
            fields={fields}
            items={visibleBookings(bookings, fields, user)}
            reload={reload}
            notify={notify}
          />
        )}
      </Data>
    </>
  );
}
function Users() {
  const [query, set] = useState("");
  return (
    <section className="panel">
      <h2>Utilizatori</h2>
      <label>
        Caută după nume sau email
        <input
          type="search"
          value={query}
          onChange={(e) => set(e.target.value)}
        />
      </label>
      <Data load={adminService.users}>
        {(users) => {
          if (!users)
            return (
              <p>
                Lista utilizatorilor va fi disponibilă după conectarea
                serviciului de administrare.
              </p>
            );
          const results = users.filter((u) =>
            (u.firstName + " " + u.lastName + " " + u.email)
              .toLowerCase()
              .includes(query.toLowerCase()),
          );
          return results.length ? (
            <div className="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Nume</th>
                    <th>Email</th>
                    <th>Rol</th>
                  </tr>
                </thead>
                <tbody>
                  {results.map((u) => (
                    <tr key={u.userId}>
                      <td>
                        {u.firstName} {u.lastName}
                      </td>
                      <td>{u.email}</td>
                      <td>{roles[u.role]}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <p>Niciun rezultat.</p>
          );
        }}
      </Data>
    </section>
  );
}
export function Dashboard() {
  const { user } = useAuth(),
    admin = user.role === "Admin";
  return (
    <>
      <h1>{admin ? "Administrare platformă" : "Panou proprietar"}</h1>
      <Data load={inventory}>
        {([fields, bookings]) => {
          const own = admin
            ? fields
            : fields.filter((f) => f.ownerId === user.userId);
          const items = visibleBookings(bookings, own, user);
          return (
            <div className="grid">
              <Link className="panel" to={admin ? "/fields" : "/owner/fields"}>
                <h2>{own.length}</h2>Terenuri
              </Link>
              <Link
                className="panel"
                to={admin ? "/admin/bookings" : "/owner/bookings"}
              >
                <h2>{items.length}</h2>Rezervări
              </Link>
              <div className="panel">
                <h2>{items.filter((b) => b.status === "Pending").length}</h2>În
                așteptare
              </div>
            </div>
          );
        }}
      </Data>
      {admin ? (
        <Users />
      ) : (
        <div className="actions">
          <Link className="button" to="/owner/fields">
            Gestionează terenuri
          </Link>
          <Link to="/owner/bookings">Vezi rezervările</Link>
        </div>
      )}
    </>
  );
}
function Editor({ field, close, saved }) {
  const { user } = useAuth(),
    { run, busy, message } = useAction();
  function submit(e) {
    e.preventDefault();
    const data = Object.fromEntries(new FormData(e.target));
    data.pricePerHour = Number(data.pricePerHour);
    run(async () => {
      if (field.id) await fieldService.update(field.id, data);
      else await fieldService.create({ ...data, ownerId: user.userId });
      saved("Teren salvat.");
    });
  }
  return (
    <form className="panel narrow" onSubmit={submit}>
      <h2>{field.id ? "Editează terenul" : "Teren nou"}</h2>
      <label>
        Nume teren
        <input
          name="name"
          defaultValue={field.name}
          required
          minLength={2}
          maxLength={100}
          pattern=".*\S.*"
        />
      </label>
      <label>
        Sport
        <select name="sport" defaultValue={field.sport}>
          {Object.entries(sports).map(([v, s]) => (
            <option key={v} value={v}>
              {s}
            </option>
          ))}
        </select>
      </label>
      <label>
        Locație
        <input
          name="location"
          defaultValue={field.location}
          required
          maxLength={200}
          pattern=".*\S.*"
        />
      </label>
      <label>
        Preț pe oră (lei)
        <input
          type="number"
          step="0.01"
          min="0.01"
          max="100000"
          required
          name="pricePerHour"
          defaultValue={field.pricePerHour}
        />
      </label>
      <label>
        Descriere
        <textarea
          name="description"
          defaultValue={field.description}
          maxLength={1000}
        />
      </label>
      {message}
      <button disabled={busy}>Salvează</button>
      <button type="button" className="light" disabled={busy} onClick={close}>
        Renunță
      </button>
    </form>
  );
}
export function MyFields() {
  const { user } = useAuth(),
    [field, edit] = useState(null),
    [notice, notify] = useState("");
  const { run, busy, message } = useAction();
  return (
    <>
      <div className="row">
        <h1>Terenurile mele</h1>
        {!field && <button onClick={() => edit({})}>Adaugă teren</button>}
      </div>
      {notice && <p role="status">{notice}</p>}
      {message}
      <Data load={fieldService.all}>
        {(fields, reload) => {
          const own = fields.filter((f) => f.ownerId === user.userId);
          function saved(msg) {
            edit(null);
            notify(msg);
            reload();
          }
          if (field)
            return (
              <Editor field={field} saved={saved} close={() => edit(null)} />
            );
          return own.length ? (
            own.map((f) => (
              <div key={f.id} className="row panel">
                <Link to={"/fields/" + f.id}>{f.name}</Link>
                {money(f.pricePerHour)} / oră
                <div className="actions">
                  <button disabled={busy} onClick={() => edit(f)}>
                    Editează
                  </button>
                  <button
                    className="light"
                    disabled={busy}
                    onClick={() => {
                      if (confirm("Ștergi terenul " + f.name + "?"))
                        run(async () => {
                          await fieldService.remove(f.id);
                          saved("Teren șters.");
                        });
                    }}
                  >
                    Șterge
                  </button>
                </div>
              </div>
            ))
          ) : (
            <p>Nu ai adăugat terenuri.</p>
          );
        }}
      </Data>
    </>
  );
}
