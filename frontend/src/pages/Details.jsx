import React, { useState } from "react";
import { Link, useParams, useNavigate } from "react-router-dom";
import { MapPin } from "lucide-react";
import { Photo } from "./Explore";
import { fieldService } from "../services/fieldService";
import { bookingService } from "../services/bookingService";
import { useAuth } from "../context/Auth";
import { Data, useAction } from "../hooks/data";
import { interval, money, sports } from "../domain";
function Reservation({ field }) {
  const { user } = useAuth(),
    go = useNavigate();
  const { run, busy, message } = useAction();
  const now = new Date();
  const today = new Date(now - now.getTimezoneOffset() * 60000)
    .toISOString()
    .slice(0, 10);
  const [hours, set] = useState(1);
  function submit(e) {
    e.preventDefault();
    const { date, start, end, notes } = Object.fromEntries(
      new FormData(e.target),
    );
    run(async () => {
      await bookingService.create({
        fieldId: field.id,
        ...interval(date, start, end),
        notes,
      });
      go("/bookings", { state: { notice: "Rezervarea a fost trimisă." } });
    });
  }
  return (
    <aside className="panel">
      <h2>{money(field.pricePerHour)} / oră</h2>
      {!user ? (
        <Link
          className="button"
          to="/login"
          state={{ from: "/fields/" + field.id }}
        >
          Autentifică-te pentru a rezerva
        </Link>
      ) : user.role !== "Customer" ? (
        <p>Doar clienții pot rezerva terenuri.</p>
      ) : (
        <form
          onSubmit={submit}
          onChange={(e) => {
            const { date, start, end } = Object.fromEntries(
              new FormData(e.currentTarget),
            );
            set(
              (new Date(date + "T" + end) - new Date(date + "T" + start)) /
                3600000,
            );
          }}
        >
          <label>
            Data
            <input
              name="date"
              type="date"
              required
              min={today}
              defaultValue={today}
            />
          </label>
          <div className="times">
            <label>
              Început
              <input name="start" type="time" required defaultValue="18:00" />
            </label>
            <label>
              Final
              <input name="end" type="time" required defaultValue="19:00" />
            </label>
          </div>
          <label>
            Observații (opțional)
            <textarea name="notes" maxLength={500} />
          </label>
          {hours > 0 && (
            <strong>Total estimat · {money(hours * field.pricePerHour)}</strong>
          )}
          {message}
          <button disabled={busy}>Rezervă terenul</button>
        </form>
      )}
    </aside>
  );
}
export function Details() {
  const { id } = useParams();
  if (!/^\d+$/.test(id)) return <p>Teren inexistent.</p>;
  return (
    <Data key={id} load={() => fieldService.get(Number(id))}>
      {(field) =>
        field ? (
          <div className="details">
            <article>
              <Photo sport={field.sport} />
              <small>{sports[field.sport]} · Imagine ilustrativă</small>
              <h1>{field.name}</h1>
              <span>
                <MapPin size={18} />
                {field.location}
              </span>
              <p>{field.description}</p>
            </article>
            <Reservation field={field} />
          </div>
        ) : (
          <p>Teren inexistent.</p>
        )
      }
    </Data>
  );
}
