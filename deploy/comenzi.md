# Comenzi de deploy — referință rapidă

Fiecare bloc spune unde se rulează: **[server]** prin SSH, **[local]** în
PowerShell pe calculatorul tău.

Valori concrete pentru instalarea curentă:

| | |
|---|---|
| Domeniu | `tripsplit.abrdns.com` |
| IP server | `129.159.222.59` |
| Cheie SSH | `$HOME\.ssh\tripsplit.key` |
| Utilizator | `ubuntu` |

---

## Conectare

**[local]**

```powershell
ssh -i "$HOME\.ssh\tripsplit.key" ubuntu@129.159.222.59
```

---

## Instalare de la zero

Doar prima dată, pe o mașină nouă.

**[server] — pachete**

```bash
sudo apt update && sudo apt install -y docker.io docker-compose-v2 git
sudo usermod -aG docker $USER
```

Deconectează-te și reconectează-te, altfel comenzile docker cer `sudo`.

**[server] — swap**, obligatoriu pe instanța de 1 GB

```bash
sudo fallocate -l 2G /swapfile
sudo chmod 600 /swapfile
sudo mkswap /swapfile
sudo swapon /swapfile
echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab
```

**[server] — porturi în firewallul local**

Regulile din consola Oracle nu sunt suficiente; imaginea Ubuntu blochează
totul local.

```bash
sudo iptables -I INPUT 6 -m state --state NEW -p tcp --dport 80 -j ACCEPT
sudo iptables -I INPUT 6 -m state --state NEW -p tcp --dport 443 -j ACCEPT
sudo netfilter-persistent save
```

**[server] — codul și configurarea**

```bash
git clone https://github.com/brindusanlarisa21/TripSplit.git && cd TripSplit
```

```bash
cat > .env << EOF
DOMAIN=tripsplit.abrdns.com
LETSENCRYPT_EMAIL=brindusanlarisa21@gmail.com
POSTGRES_DB=tripsplit
POSTGRES_USER=tripsplit
POSTGRES_PASSWORD=$(openssl rand -base64 36 | tr -d '\n')
JWT_KEY=$(openssl rand -base64 48 | tr -d '\n')
ANTHROPIC_API_KEY=PUNE_CHEIA_AICI
API_IMAGE=ghcr.io/brindusanlarisa21/tripsplit-api:latest
EOF
```

Apoi înlocuiește `PUNE_CHEIA_AICI` cu cheia Anthropic:

```bash
nano .env
```

**[server] — pornire**

```bash
docker compose pull
docker compose up -d
```

**[local] — frontendul**

Se construiește aici, nu pe server: 1 GB nu ajunge pentru Node.

```powershell
cd D:\Repos\TripSplit-frontend\frontend
$env:VITE_API_URL="https://tripsplit.abrdns.com/api"; npm run build
scp -i "$HOME\.ssh\tripsplit.key" -r dist ubuntu@129.159.222.59:~/TripSplit/
```

**[server] — pune fișierele la locul lor**

```bash
rm -rf ~/TripSplit/frontend-dist && mv ~/TripSplit/dist ~/TripSplit/frontend-dist
docker compose restart caddy
```

Repornirea e necesară doar aici, fiindcă directorul montat a fost înlocuit.

---

## Actualizări

### Backend

Push pe `master` → GitHub Actions construiește imaginea → apoi **[server]**:

```bash
cd ~/TripSplit && git pull && docker compose pull && docker compose up -d
```

### Frontend

**[local]**

```powershell
cd D:\Repos\TripSplit-frontend\frontend
$env:VITE_API_URL="https://tripsplit.abrdns.com/api"; npm run build
scp -i "$HOME\.ssh\tripsplit.key" -r dist/* ubuntu@129.159.222.59:~/TripSplit/frontend-dist/
```

Fișierele se copiază **în interiorul** directorului existent. Nu îl șterge —
dacă îl recreezi, montarea din container rămâne pe cel vechi și primești 404
până repornești Caddy.

Nu e nevoie de repornire.

---

## Verificare și diagnostic

**[server]**

```bash
docker compose ps                    # starea containerelor
docker compose logs --tail=50        # toate
docker compose logs -f api           # doar API-ul, în timp real
curl https://tripsplit.abrdns.com/health
free -h                              # memorie și swap
docker stats --no-stream             # consum pe container
```

Repornire completă:

```bash
cd ~/TripSplit && docker compose restart
```

Oprire și pornire de la zero, păstrând datele:

```bash
docker compose down && docker compose up -d
```

> `docker compose down -v` șterge și volumele, adică **baza de date**.
> Nu o folosi decât dacă chiar vrei să pierzi tot.

---

## Backup

**[server]** — programează dump-ul zilnic, o singură dată:

```bash
chmod +x ~/TripSplit/deploy/backup.sh
crontab -e
```

Adaugă linia:

```
0 3 * * * /home/ubuntu/TripSplit/deploy/backup.sh >> /home/ubuntu/backup.log 2>&1
```

Backup manual:

```bash
~/TripSplit/deploy/backup.sh
```

Restaurare:

```bash
gunzip -c ~/TripSplit/backups/tripsplit_2026-08-04_0300.sql.gz | \
  docker compose exec -T db psql -U tripsplit -d tripsplit
```

**[local]** — adu copiile la tine; un backup pe același disc cu baza de date
nu te salvează dacă pierzi mașina:

```powershell
scp -i "$HOME\.ssh\tripsplit.key" -r ubuntu@129.159.222.59:~/TripSplit/backups .
```
