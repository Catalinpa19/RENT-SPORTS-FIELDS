import React, { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { CalendarDays, ChevronLeft, ChevronRight } from "lucide-react";
import { Data, useAction } from "../hooks/data";
import { useAuth } from "../context/Auth";
import { bookingService } from "../services/bookingService";
import { demo } from "../services/api";
import { interval, money } from "../domain";

function dateKey(day) {
  return new Date(day - day.getTimezoneOffset() * 60000)
    .toISOString()
    .slice(0, 10);
}
const hour = (n) => String(n).padStart(2, "0") + ":00";
const localTime = (iso) =>
  new Date(iso).toLocaleTimeString("ro-RO", {
    hour: "2-digit",
    minute: "2-digit",
  });
export default function Reservation({ field }) {
  const { user } = useAuth(),
    go = useNavigate();
  const { run, busy, message } = useAction();
  const now = new Date(),
    today = dateKey(now);
  const [date, setDate] = useState(() =>
    dateKey(
      new Date(
        now.getFullYear(),
        now.getMonth(),
        now.getDate() + (now.getHours() >= 18 ? 1 : 0),
      ),
    ),
  );
  const [start, setStart] = useState("18:00"),
    [end, setEnd] = useState("19:00");
  const [notes, setNotes] = useState("");
  const [version, refresh] = useState(0);
  const customer = user?.role === "Customer";
  const day = new Date(date + "T00:00");
  const shift = (n) => {
    const next = new Date(day);
    next.setDate(next.getDate() + n);
    return next;
  };
  const nextDay = shift(1);
  const at = (time) => new Date(date + "T" + time);
  const hours = (at(end) - at(start)) / 3600000;
  function submit(e) {
    e.preventDefault();
    run(async () => {
      const times = interval(date, start, end);
      try {
        await bookingService.create({ fieldId: field.id, ...times, notes });
      } catch (error) {
        refresh((i) => i + 1);
        throw error;
      }
      go("/bookings", {
        state: {
          notice: demo
            ? "Rezervarea a fost trimisă. În demonstrație, intră ca proprietar în aceeași filă pentru a o confirma."
            : "Rezervarea a fost trimisă. După confirmare poți continua plata.",
        },
      });
    });
  }
  return (
    <aside className="panel schedule">
      <h2>{money(field.pricePerHour)} / oră</h2>
      <h3>
        <CalendarDays size={20} /> Disponibilitate
      </h3>
      <div className="day-picker">
        <button
          className="light"
          disabled={!date || date <= today}
          aria-label="Ziua precedentă"
          onClick={() => setDate(dateKey(shift(-1)))}
        >
          <ChevronLeft size={18} />
        </button>
        <input
          aria-label="Data"
          name="date"
          type="date"
          required
          min={today}
          value={date}
          onChange={(e) => setDate(e.target.value)}
        />
        <button
          className="light"
          disabled={!date}
          aria-label="Ziua următoare"
          onClick={() => setDate(dateKey(nextDay))}
        >
          <ChevronRight size={18} />
        </button>
      </div>
      {!date || date < today ? (
        <p>Alege o dată începând de azi.</p>
      ) : (
        <Data
          key={date + "-" + version}
          load={() => bookingService.availability(field.id, date)}
        >
          {(slots) => {
            const taken = (a, b) =>
              slots.some(
                (s) =>
                  Date.parse(s.startsAt) < at(b) &&
                  Date.parse(s.endsAt) > at(a),
              );
            const collision = hours > 0 && taken(start, end);
            return (
              <>
                <p className="occupied">
                  {slots.length
                    ? "Intervale ocupate"
                    : "Nicio rezervare în această zi."}
                </p>
                {slots.map((s) => (
                  <span className="blocked-time" key={s.startsAt}>
                    {Date.parse(s.startsAt) < day
                      ? "00:00"
                      : localTime(s.startsAt)}{" "}
                    –{" "}
                    {Date.parse(s.endsAt) >= nextDay
                      ? "24:00"
                      : localTime(s.endsAt)}
                  </span>
                ))}
                {customer && (
                  <>
                    <p>
                      Alege o oră de început sau introdu manual intervalul
                      dorit.
                    </p>
                    <div className="slots">
                      {Array.from({ length: 16 }, (_, i) => {
                        const a = hour(i + 7),
                          b = hour(i + 8),
                          occupied = taken(a, b);
                        return (
                          <button
                            key={a}
                            type="button"
                            className={occupied ? "blocked" : ""}
                            disabled={occupied || at(a) <= new Date() || busy}
                            aria-pressed={a === start && b === end && !occupied}
                            title={occupied ? "Interval ocupat" : a + " – " + b}
                            onClick={() => {
                              setStart(a);
                              setEnd(b);
                            }}
                          >
                            {a}
                          </button>
                        );
                      })}
                    </div>
                    <small>Ore locale · Intervalele ocupate sunt tăiate.</small>
                    <form onSubmit={submit}>
                      <div className="times">
                        <label>
                          Început
                          <input
                            name="start"
                            type="time"
                            required
                            value={start}
                            onChange={(e) => setStart(e.target.value)}
                          />
                        </label>
                        <label>
                          Final
                          <input
                            name="end"
                            type="time"
                            required
                            value={end}
                            onChange={(e) => setEnd(e.target.value)}
                          />
                        </label>
                      </div>
                      <label>
                        Observații (opțional)
                        <textarea
                          name="notes"
                          maxLength={500}
                          value={notes}
                          onChange={(e) => setNotes(e.target.value)}
                        />
                      </label>
                      {hours > 0 && (
                        <strong>
                          Total estimat · {money(hours * field.pricePerHour)}
                        </strong>
                      )}
                      {collision ? (
                        <p role="alert">
                          Intervalul este deja ocupat. Alege altă oră.
                        </p>
                      ) : (
                        message
                      )}
                      <button disabled={busy || collision}>
                        Rezervă terenul
                      </button>
                    </form>
                  </>
                )}
              </>
            );
          }}
        </Data>
      )}
      {!user ? (
        <Link
          className="button"
          to="/login"
          state={{ from: "/fields/" + field.id }}
        >
          Autentifică-te pentru a rezerva
        </Link>
      ) : (
        !customer && <p>Doar clienții pot rezerva terenuri.</p>
      )}
    </aside>
  );
}
