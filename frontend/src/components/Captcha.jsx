import React, { useEffect, useRef, useState } from "react";

let ready;
function loadWidget() {
  if (window.turnstile) return Promise.resolve(window.turnstile);
  return (ready ??= new Promise((resolve, reject) => {
    const script = document.createElement("script");
    script.src =
      "https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit";
    script.onload = () => resolve(window.turnstile);
    script.onerror = () => {
      ready = null;
      reject(Error("CAPTCHA nu s-a încărcat. Reîncarcă pagina."));
    };
    document.head.append(script);
  }));
}

export function Captcha() {
  const host = useRef(null);
  const [error, setError] = useState("");
  useEffect(() => {
    let active = true,
      widget;
    const sitekey = import.meta.env.VITE_TURNSTILE_SITE_KEY;
    if (!sitekey) {
      setError("Cheia publică Turnstile nu este configurată.");
      return;
    }
    loadWidget()
      .then((api) => {
        if (active)
          widget = api.render(host.current, {
            sitekey,
            size: "flexible",
            "response-field-name": "captchaToken",
            "error-callback": () => setError("Verificarea CAPTCHA a eșuat."),
            callback: () => setError(""),
          });
      })
      .catch((e) => {
        if (active) setError(e.message);
      });
    return () => {
      active = false;
      if (widget != null) window.turnstile.remove(widget);
    };
  }, []);
  return (
    <>
      <div ref={host} />
      {error && <p role="alert">{error}</p>}
    </>
  );
}
