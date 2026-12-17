# SportBook · Verificare după baremul PDF

Verificare din 17 decembrie 2026. Punctajul final aparține evaluatorului.

| Nota | Implementare și demonstrație | Stadiu |
| --- | --- | --- |
| 2 | PostgreSQL cu Users, Fields și Bookings, chei externe pentru proprietar, client și teren. Datele despre client și teren apar în DTO-uri prin relații, fără duplicarea numelor în rezervări. Prețul fixat la confirmare este o valoare istorică. Controlere, servicii, DTO-uri, componente React. Demonstrează căutarea, înregistrarea, adăugarea unui teren, rezervarea și confirmarea. Imagini, text și linkuri pe pagina principală, tabel în Administrare. | Implementat. Structura este compatibilă cu 3NF pentru dependențele modelate. |
| 3 | Clasele User, Field și Booking, interfața ICurrentUserService, autentificare JWT și autorizare pe roluri în API. | Testat cu PostgreSQL. Fără token, GET /api/Bookings răspunde 401. |
| 4 | User moștenește Person. GlobalExceptionHandler tratează ArgumentException, KeyNotFoundException, DbUpdateException și alte cazuri. Caruselul are săgeți și indicatori. Cardurile folosesc animația appear. | Implementat. |
| 5 | frontend/src/styles/base.css și explore.css conțin peste zece proprietăți distincte și reguli pentru telefon, tabletă și desktop. | Implementat. |
| 6 | Git, două fluxuri în .github/workflows, 17 teste .NET, 7 teste unitare JavaScript și 5 teste în browser. | Testele au trecut local. Rularea CI pentru modificările locale urmează după publicarea surselor. |
| 7 | Serilog scrie zilnic în logs/sportbook-*.log. Exemple verificate pentru creare teren, rezervare, confirmare și încărcare, cu identificator de utilizator. [Demo public](https://andrei1609.github.io/sportbook-demo/). | HTTP 200 și navigare verificate. Demo-ul public folosește date fictive locale. |
| 8 | Lighthouse SEO pentru pagina publică a obținut 100/100. Raport local în artifacts/lighthouse.html. Stripe Checkout pentru rezervări confirmate cu verificarea sumei, monedei, sesiunii și semnăturii webhook. | Plată de test de 100 RON verificată pe 17 decembrie 2026 în Stripe Sandbox. Webhook semnat acceptat cu HTTP 200. Rezervarea a rămas plătită după reîncărcare. |
| 9 | Bearer JWT explicit și control Sec-Fetch-Site, randare React fără HTML introdus direct, CSP, interogări EF Core parametrizate. Upload autorizat de imagini JPG/JPEG/PNG de maximum 12 MiB. Verificarea extensiei și decodarea sunt obligatorii. | Cerere POST cross-site respinsă cu 403. Încărcare PNG verificată. |
| 10 | Limită de 100 de cereri pe IP pe minut. Turnstile în ambele formulare și verificarea tokenului și a domeniului pe server. ImageFilter reconstruiește imaginea fără metadate sau date anexate și o recomprimă JPEG pentru reducerea riscului steganografic. | Pe HTTPS local, înregistrarea cu widgetul real a primit 200, iar tokenul invalid a primit 400. Apache 2.4.72 a refuzat accesul la opt căi protejate cu 403. [Security Headers Inspector 2.1.0 a acordat A+, 6/6 și 100%](docs/security-headers-local.png). |

## Demonstrație pentru evaluare

1. Deschide demo-ul public, schimbă imaginea din carusel și caută un teren.
2. Din Autentificare alege Client. Rezervă un interval în viitor și încearcă același interval din nou pentru a vedea conflictul.
3. Deconectează-te și alege Proprietar în aceeași filă. Confirmă rezervarea și gestionează terenurile.
4. Pentru o cerere nouă, selectează „Proprietar · Solicit aprobare” la înregistrare sau „Solicită cont de proprietar” în profil. Intră cu rolul Administrator pentru a aproba sau respinge cererea în tabelul Utilizatori. Autentifică-te din nou cu contul aprobat.
   În aplicația locală folosește `./scripts/Show-EvaluationAccounts.ps1` într-un terminal privat pentru datele de acces. În demonstrația publică păstrează aceeași filă și folosește rolurile de la Autentificare.
5. Pentru CAPTCHA, plăți, încărcări și jurnale pornește aplicația completă conform [instrucțiunilor](README.md). Verifică înregistrarea cu Turnstile, jurnalul din directorul de rulare și testele.
6. Pentru verificarea locală pornește Apache conform [ghidului](README.md#local-https-evaluation-on-windows). Rulează `node scripts/check-local-https.mjs --real-widget`. Paginile și lista terenurilor trebuie să răspundă cu 200. Căile /logs/, /uploads/, /bin/, /obj/, /.git/config, /.env, /appsettings.json și /.htaccess trebuie să răspundă cu 403. Verifică extensia la https://localhost:8443. Rezultatul se aplică serverului local, iar GitHub Pages servește separat demonstrația statică.
