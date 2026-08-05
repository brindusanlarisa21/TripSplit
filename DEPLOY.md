# Deploy TripSplit pe Oracle Cloud Always Free

Tot ce ai nevoie rulează pe o singură mașină virtuală: baza de date, API-ul și
frontendul, în spatele unui proxy care își ia singur certificatul HTTPS.

---

## 0. Contul Oracle Cloud

Înregistrare pe <https://www.oracle.com/cloud/free/>. Cere număr de telefon și
un card real — cardurile preplătite și cele virtuale sunt respinse. Nu se
taxează nimic cât rămâi pe resurse Always Free.

**Regiunea de bază nu se mai poate schimba după înregistrare.** Pentru România,
alege Frankfurt sau Amsterdam.

Primești 30 de zile de probă cu 300 $ credit, apoi contul trece pe Always Free
și **orice resursă peste limitele gratuite e ștearsă**. Creează deci instanța
direct în specificațiile gratuite și nu apăsa „Upgrade to Pay As You Go".

Limitele permanente: până la 4 OCPU și 24 GB RAM pe forme ARM `A1.Flex`,
200 GB stocare, 10 TB trafic lunar.

## 1. Mașina virtuală

În Oracle Cloud → **Compute → Instances → Create instance**:

- **Image**: Ubuntu 24.04
- **Shape**: `VM.Standard.A1.Flex` — 2 OCPU și 12 GB RAM sunt mai mult decât
  suficiente. Ai voie la 4 OCPU / 24 GB în total, permanent gratuit.
- **IP public**: cel efemer, atribuit automat, rămâne același cât există
  instanța — inclusiv peste opriri și porniri. Dispare doar dacă termini
  instanța. Unul *rezervat* e de preferat pe termen lung, fiindcă poate fi mutat
  pe altă mașină dacă o recreezi, dar nu e necesar ca să pornești.
- Salvează cheia SSH pe care ți-o oferă la creare. Fără ea nu mai intri.

> `Out of host capacity` e frecvent pe formele ARM gratuite — sunt foarte
> căutate. Ce ajută: alt Availability Domain din aceeași regiune, ore cu trafic
> mic, sau cereri mai mici (1 OCPU / 6 GB trece mai ușor decât 4 / 24).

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

## 3. Docker și swap

```bash
sudo apt update && sudo apt install -y docker.io docker-compose-v2 git
sudo usermod -aG docker $USER
```

Ieși și reintră prin SSH ca să se aplice grupul.

### Swap — obligatoriu pe instanța de 1 GB

Fără el, kernelul omoară procese la primul vârf de memorie.

```bash
sudo fallocate -l 2G /swapfile
sudo chmod 600 /swapfile
sudo mkswap /swapfile
sudo swapon /swapfile
echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab
```

Verifică cu `free -h` că apare 2 GB de swap.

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

Se construiește **pe calculatorul tău**, nu pe server — 1 GB nu ajunge confortabil
pentru Node, iar rezultatul sunt doar niște fișiere statice.

`VITE_API_URL` se fixează la build, deci trebuie să conțină domeniul final.

În PowerShell, în repoul de frontend:

```bash
$env:VITE_API_URL="https://tripsplit.abrdns.com/api"; npm run build
```

Apoi urci conținutul în directorul pe care Caddy îl servește:

```bash
scp -i "$HOME\.ssh\tripsplit.key" -r dist/* ubuntu@129.159.222.59:~/TripSplit/frontend-dist/
```

Copiază fișierele **în interiorul** directorului existent. Dacă îl ștergi și îl
recreezi, montarea din container rămâne legată de vechiul director și site-ul
răspunde 404 până repornești Caddy.

La fiecare modificare de interfață repeți cei doi pași. Nu e nevoie să
repornești nimic — Caddy servește fișierele direct de pe disc.

Lista completă de comenzi, grupate după unde se rulează, e în
[deploy/comenzi.md](deploy/comenzi.md).

## 6. Pornirea

Imaginea API-ului e construită de GitHub Actions la fiecare push pe `master` și
publicată în GitHub Container Registry. Serverul doar o descarcă — pe o mașină
cu 1 GB nu se poate compila .NET.

Dacă pachetul e privat, autentifică-te o singură dată cu un token GitHub care
are drept `read:packages`:

```bash
echo TOKENUL_TAU | docker login ghcr.io -u brindusanlarisa21 --password-stdin
```

Apoi:

```bash
cd ~/TripSplit
docker compose pull
docker compose up -d
```

Urmărește pornirea cu:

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

## Deploy automat din GitHub Actions

Odată configurat, un push pe `master` construiește imaginea, o publică și
repornește stiva pe server. Frontendul are propriul workflow, în repoul lui.

### 1. O cheie SSH doar pentru deploy

Pe calculatorul tău, nu pe server:

```bash
ssh-keygen -t ed25519 -f deploy_key -N "" -C "github-actions"
```

Pune cheia **publică** pe server:

```bash
cat deploy_key.pub | ssh -i "$HOME\.ssh\tripsplit.key" ubuntu@129.159.222.59 \
  'cat >> ~/.ssh/authorized_keys'
```

Nu folosi cheia cu care intri tu. Una separată se poate revoca fără să-ți
pierzi accesul, ștergând linia din `authorized_keys`.

### 2. Secretele în GitHub

În **ambele** repouri: Settings → Secrets and variables → Actions.

| Nume | Tip | Valoare |
|---|---|---|
| `DEPLOY_SSH_KEY` | Secret | conținutul fișierului `deploy_key`, cheia privată, integral |
| `DEPLOY_HOST` | Secret | `129.159.222.59` |
| `DEPLOY_USER` | Secret | `ubuntu` |

Doar în repoul de frontend, la tabul **Variables**, nu Secrets:

| Nume | Valoare |
|---|---|
| `VITE_API_URL` | `https://tripsplit.abrdns.com/api` |

### 3. Fă scriptul executabil, o singură dată

```bash
chmod +x ~/TripSplit/deploy/update.sh
```

### Ce trebuie să știi despre riscuri

Cheia privată stă în GitHub și are acces la server. Cine capătă drept de scriere
pe repo poate rula comenzi acolo — asta e inerent oricărui deploy automat.
Pull request-urile din fork-uri **nu** primesc secretele, deci repoul public nu
e o problemă în sine.

Poți restrânge cheia de backend la o singură comandă, editând linia ei din
`~/.ssh/authorized_keys` de pe server:

```
command="bash ~/TripSplit/deploy/update.sh",no-port-forwarding,no-pty ssh-ed25519 AAAA...
```

Atunci o cheie furată nu mai deschide un shell. Reține că restricția blochează
și `scp`, deci frontendul ar avea nevoie de a doua cheie, nerestricționată.

## Actualizări manuale

Backend: după ce push-ul pe `master` a trecut prin GitHub Actions,

```bash
cd ~/TripSplit && git pull && docker compose pull && docker compose up -d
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
