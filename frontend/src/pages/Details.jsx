import React from "react";
import { useParams } from "react-router-dom";
import { MapPin } from "lucide-react";
import { Photo } from "./Explore";
import { fieldService } from "../services/fieldService";
import { Data } from "../hooks/data";
import { sports } from "../domain";
import Reservation from "../components/Reservation";
import "../styles/reservations.css";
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
