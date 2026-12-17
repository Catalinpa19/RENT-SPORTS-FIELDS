import React, { useState } from "react";
import { api } from "../services/api";
import { useAction } from "../hooks/data";

export function Upload() {
  const { busy, run, message } = useAction();
  const [notice, set] = useState("");
  function submit(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const body = new FormData(form);
    set("");
    run(async () => {
      if (body.get("file").size > 12 * 1024 * 1024)
        throw Error("Fișierul depășește 12 MB.");
      const result = await api("Uploads", "POST", body);
      form.reset();
      set("Imagine filtrată și salvată în arhiva privată · " + result.fileName);
    });
  }
  return (
    <form className="panel" onSubmit={submit}>
      <h2>Arhivă foto</h2>
      <label>
        Imagine JPG sau PNG, maximum 12 MB
        <input type="file" name="file" required accept=".jpg,.jpeg,.png" />
      </label>
      {message}
      {notice && <p role="status">{notice}</p>}
      <button disabled={busy}>Încarcă imaginea</button>
    </form>
  );
}
