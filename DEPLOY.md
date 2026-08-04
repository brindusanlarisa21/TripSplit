# Deploy TripSplit pe Oracle Cloud Always Free

Tot ce ai nevoie rulează pe o singură mașină virtuală: baza de date, API-ul și
frontendul, în spatele unui proxy care își ia singur certificatul HTTPS.

---

## 1. Mașina virtuală

În Oracle Cloud → **Compute → Instances → Create instance**:

- **Image**: Ubuntu 24.04
- **Shape**: `VM.Standard.A1.Flex` — 2 OCPU și 12 GB RAM sunt mai mult decât
  suficiente. Ai voie la 4 OCPU / 24 GB în total, permanent gratuit.
- Salvează cheia SSH pe care ți-o oferă la creare. Fără ea nu mai intri.

> Dacă îți dă `Out of host capacity`, încearcă alt Availability Domain sau
> revino peste câteva ore. E frecvent la formele ARM gratuite.

### Deschide porturile

Trebuie făcut în **două** locuri, altfel site-ul nu răspunde:

**a) În rețeaua virtuală** — Networking → Virtual Cloud Networks → subnet →
Security List → Add Ingress Rules, pentru `0.0.0.0/0`, TCP, porturile 80 și 443.

**b) În firewallul din mașină** — imaginile Ubuntu de la Oracle vin cu iptables
care blochează tot. Conectat prin SSH:

```bash
sudo iptables -I INPUT 6 -m state --state NEW -p tcp --dport 80 -j ACCEPT
sudo iptables -I INPUT 6 -m state --state NEW -p tcp --dport 443 -j ACCEPT
sudo netfilter-persistent save
```

## 2. Domeniul

Ai nevoie de un domeniu care să indice spre IP-ul public al mașinii — Caddy nu
poate obține certificat pentru o adresă IP. Un `.ro` costă câțiva euro pe an;
alternativ, un subdomeniu gratuit de la DuckDNS merge la fel de bine.

Creează un record **A** de la domeniu către IP-ul public și așteaptă să se
propage (`dig +short domeniul.tau` trebuie să întoarcă IP-ul).

## 3. Docker

```bash
sudo apt update && sudo apt install -y docker.io docker-compose-v2 git
sudo usermod -aG docker $USER
```

Ieși și reintră prin SSH ca să se aplice grupul.

## 4. Codul și configurarea

```bash
git clone https://github.com/brindusanlarisa21/TripSplit.git
cd TripSplit
cp .env.example .env
```

Completează `.env`. Pentru parole și cheia JWT folosește valori generate, nu
inventate:

```bash
openssl rand -base64 36   # POSTGRES_PASSWORD
openssl rand -base64 48   # JWT_KEY
```

`DOMAIN` se scrie fără `https://`.

## 5. Frontendul

Se construiește o singură dată și rezultatul e servit ca fișiere statice.
`VITE_API_URL` se fixează la build, deci trebuie să conțină domeniul final:

```bash
sudo apt install -y nodejs npm
cd ~
git clone https://github.com/brindusanlarisa21/frontend.git tripsplit-frontend
cd tripsplit-frontend/frontend
npm ci
VITE_API_URL=https://DOMENIUL_TAU/api npm run build
cp -r dist ~/TripSplit/frontend-dist
```

## 6. Pornirea

```bash
cd ~/TripSplit
docker compose up -d --build
```

Prima construire durează câteva minute pe ARM. Urmărește pornirea cu:

```bash
docker compose logs -f
```

Migrările bazei de date se aplică singure la pornirea API-ului. Caddy cere
certificatul de la Let's Encrypt în primele secunde — dacă DNS-ul nu e încă
propagat, va tot încerca, deci verifică întâi domeniul.

Testează: `curl https://DOMENIUL_TAU/health` trebuie să întoarcă `{"status":"ok"}`.

## 7. Backup

Datele nu sunt salvate de nimeni în locul tău. Programează dump-ul zilnic:

```bash
chmod +x ~/TripSplit/deploy/backup.sh
crontab -e
# adaugă:
0 3 * * * /home/ubuntu/TripSplit/deploy/backup.sh >> /home/ubuntu/backup.log 2>&1
```

Dump-urile stau în `~/TripSplit/backups/` și se păstrează două săptămâni.
**Copiază-le periodic în altă parte** — un backup care stă pe același disc cu
baza de date nu te salvează dacă pierzi mașina.

Restaurare:

```bash
gunzip -c backups/tripsplit_2026-08-04_0300.sql.gz | \
  docker compose exec -T db psql -U tripsplit -d tripsplit
```

---

## Actualizări ulterioare

```bash
cd ~/TripSplit && git pull && docker compose up -d --build
```

Pentru frontend, reia pasul 5 — reține că `VITE_API_URL` se fixează la build,
deci trebuie reconstruit dacă schimbi domeniul.

## Unde stau secretele

| Unde | Ce conține |
|---|---|
| `appsettings.json` | doar valori goale și setări publice — se comite |
| `appsettings.Development.json` | secretele tale locale — ignorat de Git |
| `.env` de pe server | secretele de producție — ignorat de Git |

Dacă o cheie ajunge din greșeală într-un commit, consider-o compromisă: rotește-o
la furnizor, nu doar șterge-o din fișier.
