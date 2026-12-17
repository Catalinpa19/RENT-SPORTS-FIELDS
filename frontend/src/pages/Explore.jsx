import React, { useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import {
  MapPin,
  Search,
  Trophy,
  ArrowRight,
  ArrowUpRight,
  ChevronLeft,
  ChevronRight,
} from "lucide-react";
import { sports, matches, money } from "../domain";
import { fieldService } from "../services/fieldService";
import { Data } from "../hooks/data";
import { useAuth } from "../context/Auth";
export function Photo({ sport }) {
  return (
    <div
      className={"photo " + sport}
      role="img"
      aria-label={"Imagine ilustrativă · " + (sports[sport] || "Tenis")}
    />
  );
}
function SearchForm({ sport, location }) {
  const go = useNavigate();
  return (
    <form
      className="search"
      onSubmit={(e) => {
        e.preventDefault();
        go("/fields?" + new URLSearchParams(new FormData(e.target)));
      }}
    >
      <label>
        <Trophy />
        Sport
        <select name="sport" defaultValue={sport}>
          <option value="">Toate sporturile</option>
          {Object.entries(sports).map(([v, s]) => (
            <option key={v} value={v}>
              {s}
            </option>
          ))}
        </select>
      </label>
      <label>
        <MapPin />
        Locație
        <input
          type="search"
          name="location"
          defaultValue={location}
          placeholder="Oraș sau cartier"
        />
      </label>
      <button>
        <Search size={20} />
        Caută terenuri
      </button>
    </form>
  );
}
function Card({ field: f }) {
  const { user } = useAuth();
  return (
    <Link className="card" to={"/fields/" + f.id}>
      <Photo sport={f.sport} />
      <span className="tag">{sports[f.sport]}</span>
      <div className="info">
        <h3>{f.name}</h3>
        <span>
          <MapPin size={16} />
          {f.location}
        </span>
        <div className="row">
          <div>
            <strong>{money(f.pricePerHour)}</strong> / oră
          </div>
          <span className="reserve-link">
            {!user || user.role === "Customer"
              ? "Rezervă acum"
              : "Vezi programul"}{" "}
            <ArrowUpRight size={17} />
          </span>
        </div>
      </div>
    </Link>
  );
}
function Hero() {
  const slides = ["heroShot", "Football", "Padel"];
  const [index, set] = useState(0);
  return (
    <section className="hero">
      <Photo sport={slides[index]} />
      <div className="intro">
        <h1>
          Terenul tău.
          <br />
          <em>Jocul tău.</em>
        </h1>
        <p>Descoperă și rezervă terenuri sportive în orașul tău.</p>
      </div>
      <div className="controls">
        {slides.map((s, i) => (
          <button
            key={s}
            aria-label={"Imaginea " + (i + 1)}
            className={index === i ? "dot selected" : "dot"}
            onClick={() => set(i)}
          />
        ))}
        <button
          aria-label="Imaginea anterioară"
          onClick={() => set((index + 2) % 3)}
        >
          <ChevronLeft />
        </button>
        <button
          aria-label="Imaginea următoare"
          onClick={() => set((index + 1) % 3)}
        >
          <ChevronRight />
        </button>
      </div>
    </section>
  );
}
export function Explore({ home }) {
  const [query] = useSearchParams(),
    sport = query.get("sport") || "",
    location = query.get("location") || "";
  return (
    <>
      {home ? <Hero /> : <h1>Explorează terenurile</h1>}
      <SearchForm key={query.toString()} sport={sport} location={location} />
      <div className="row heading">
        <h2>{home ? "Terenuri recomandate" : "Rezultate"}</h2>
        {home ? (
          <Link to="/fields">
            Vezi toate <ArrowRight size={18} />
          </Link>
        ) : (
          <Link to="/fields">Resetează filtrele</Link>
        )}
      </div>
      <Data load={fieldService.all}>
        {(fields) => {
          const results = home
            ? fields.slice(0, 3)
            : fields.filter((f) => matches(f, sport, location));
          return results.length ? (
            <div className="grid">
              {results.map((f) => (
                <Card field={f} key={f.id} />
              ))}
            </div>
          ) : (
            <p>Nu am găsit terenuri. Încearcă alt sport sau altă locație.</p>
          );
        }}
      </Data>
    </>
  );
}
