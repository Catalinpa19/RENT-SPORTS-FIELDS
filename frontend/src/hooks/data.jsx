import React, { useEffect, useState } from "react";
export function Data({ load, children }) {
  const [version, set] = useState(0),
    [result, setResult] = useState({});
  const reload = () => {
    setResult({});
    set((n) => n + 1);
  };
  useEffect(() => {
    let current = true;
    load()
      .then((data) => {
        if (current) setResult({ data });
      })
      .catch((e) => {
        if (current) setResult({ error: e.message });
      });
    return () => {
      current = false;
    };
  }, [version]);
  if (result.error)
    return (
      <div className="panel">
        <p role="alert">{result.error}</p>
        <button onClick={reload}>Reîncearcă</button>
      </div>
    );
  if (!("data" in result)) return <p role="status">Se încarcă…</p>;
  return children(result.data, reload);
}
export function useAction() {
  const [busy, set] = useState(false),
    [error, fail] = useState("");
  async function run(fn) {
    set(true);
    fail("");
    try {
      await fn();
    } catch (e) {
      fail(e.message);
    } finally {
      set(false);
    }
  }
  return {
    run,
    busy,
    message: error ? (
      <p role="alert">{error}</p>
    ) : busy ? (
      <p role="status">Se procesează…</p>
    ) : null,
  };
}
