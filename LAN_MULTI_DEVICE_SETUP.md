# CabreraPharmacy — 3-Device LAN Real-Time Synchronization Setup Guide

This guide configures **3 Windows PCs** on the same Local Area Network (Wi-Fi or Ethernet) so **Super Admin, Admin, and Staff/POS terminals** share one live MySQL database with real-time updates (default **2 seconds**, configurable 1–5 seconds).

```
[PC #1: Host PC (MySQL + CabreraPharmacy)]
         ▲                     ▲
         │ LAN (TCP 3306)      │ LAN (TCP 3306)
         │                     │
[PC #2: POS / Admin PC]   [PC #3: POS / Staff PC]
```

---

## Step 1: Prepare PC #1 (Host PC Running MySQL / XAMPP)

### 1.1 Assign a Static LAN IP on PC #1
So PC #2 and PC #3 always find PC #1 even after a router reboot:
1. Open **Command Prompt** on PC #1 and run `ipconfig` to note your current IPv4 Address (for example `192.168.1.100`), Subnet Mask (`255.255.255.0`), and Default Gateway (`192.168.1.1`).
2. Either set a **DHCP Reservation** in your router for PC #1, or set a Static IPv4 in Windows **Settings → Network & Internet → Properties → IP assignment → Edit → Manual**.

### 1.2 Allow LAN Connections in MySQL (`my.ini`)
1. Open `C:\xampp\mysql\bin\my.ini` (or your MySQL Server `my.ini`).
2. Under `[mysqld]`, ensure `bind-address` listens on the LAN and connection/lock timeouts are set cleanly:
   ```ini
   [mysqld]
   port=3306
   bind-address=0.0.0.0
   max_connections=100
   innodb_lock_wait_timeout=15
   ```
   *(Make sure `skip-networking` is NOT enabled.)*
3. Restart the **MySQL** service in XAMPP Control Panel (or Windows Services).

### 1.3 Create the Dedicated LAN MySQL Account
1. Open **phpMyAdmin** (or MySQL CLI) on PC #1 as `root`.
2. Open [`CabreraPharmacy/Migrations/LAN_Host_Setup.sql`](CabreraPharmacy/Migrations/LAN_Host_Setup.sql), change `'ChangeThisStrongLanPassword!'` to your chosen password, and execute it.
3. Confirm the verification query at the bottom shows:
   - `cabrera_pos` user created
   - Core tables using `ENGINE = InnoDB`
   - Migration `V001` present in `pharmacy_feature_migrations`

### 1.4 Allow TCP Port 3306 in Windows Firewall (Host PC Only)
Run **PowerShell as Administrator** on PC #1:
```powershell
New-NetFirewallRule -DisplayName "CabreraPharmacy MySQL LAN (3306)" `
  -Direction Inbound -Protocol TCP -LocalPort 3306 -Profile Private -Action Allow
```
*(Ensure PC #1's Wi-Fi/Ethernet network profile is set to **Private**, not Public.)*

---

## Step 2: Configure All 3 Devices in CabreraPharmacy

1. Launch **CabreraPharmacy** on **PC #1, PC #2, and PC #3**.
2. On the Login screen, click **Server Settings** in the bottom-right status bar (or press **`Ctrl + Shift + D`**).
3. Enter the shared Host PC settings:
   - **PC #1 (Host PC):** Host = `localhost` (or `192.168.1.100`), Port = `3306`, Database = `cabreradb`, User = `cabrera_pos`, Password = *(your LAN password)*
   - **PC #2 & PC #3 (Client PCs):** Host = `192.168.1.100` *(PC #1's static LAN IP)*, Port = `3306`, Database = `cabreradb`, User = `cabrera_pos`, Password = *(your LAN password)*
   - **Real-Time Sync Interval:** `2 seconds (Recommended)` (or `1 second` on wired Ethernet)
4. Click **Test Connection** — confirm it reports **Connected**, **Schema OK**, and **V001 active**.
5. Click **Save & Apply** — this saves `dbconfig.json` automatically for that PC.

> **Fast Deployment Tip:** Once configured on PC #2, you can copy its `dbconfig.json` file directly next to `CabreraPharmacy.exe` on PC #3.

---

## Step 3: 3-Device Real-Time Sync Verification Checklist

Run these quick tests with all 3 PCs logged in simultaneously:

1. **Live POS → Dashboard & Reports:** Complete a sale on PC #2 (Staff). Within ~2 seconds, verify PC #1 (Super Admin / Admin Dashboard & Sales Report) and PC #3 (POS available stock & low-stock warning) update automatically without clicking Refresh.
2. **Simultaneous Checkout Safety:** Add the same last-few-units medicine to carts on PC #2 and PC #3 and click Checkout at the same time. One checkout succeeds; the second either succeeds with remaining stock or cleanly blocks with *"Insufficient Saleable Stock"* and refreshes its stock immediately—with zero negative inventory and zero deadlock crashes.
3. **Live Price & Product Sync:** Update a medicine's retail/wholesale price in Admin **Price Manager** on PC #1. Within ~2 seconds, verify PC #2 and PC #3 POS screens reflect the new price.
4. **Live Restock & Expiry Sync:** Record a new batch in **Restock** on PC #3. Verify **Inventory**, **Expiry Management**, and **POS stock** update across PC #1 and PC #2.
5. **Live Wholesale Client Sync:** Add or update a wholesale client on PC #2. Verify PC #3 sees the client immediately in Wholesale mode.
6. **Live Account Deactivation:** Deactivate a test Staff account from Super Admin **Accounts** on PC #1 while that account is signed in on PC #3. Within ~2 seconds, PC #3 ends the session and returns to the Login screen.
7. **LAN Disconnect / Reconnect Recovery:** Temporarily unplug Ethernet / toggle Wi-Fi on PC #2. Confirm the header badge switches to amber **`● Reconnecting...`**, and once reconnected switches back to green **`● Live Sync`** and immediately catches up all views.
