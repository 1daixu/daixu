# Dai Xu — 1daixu

Developer building practical tools for hotels, deals, and everyday automation. I build things people actually use at a front desk, not just demos.

## Projects

### 1. bridge-gui-9526 — Hotel ID Card Bridge

A C# WinForms program for a hotel front desk. It reads Chinese ID cards with a 精伦 iDR210 reader and posts guest data to the hotel all-in-one terminal for police-network upload. The terminal address is configurable in `config.txt` and is not hard-coded in this portfolio.

- ID card read → name, gender, ethnicity, birthdate, address, ID number, issuing authority, validity dates, and ID photo
- Floating window on the front-desk PC, with a clipboard window on right-click and a leaders list (searchable, click-to-copy)
- Runs on Windows 7 at a real front desk, built with `build_gui9526.bat`
- Stack: C#, WinForms

Status: in daily use. A sanitized demo copy is in [`bridge-gui-9526/`](bridge-gui-9526/) in this repo — internal IPs, internal paths, and guest lists removed.

### 2. Super Wool Space / 超级羊毛空间 — Deals Radar

A full-stack deals radar that aggregates global offers, forum posts, and free quotas into one board, with scheduled collection and a dark radar-style UI.

- 19 server actions, 13 scheduled jobs, 3 seed offers
- Sources include 懒猫, 鸡蛋, 白嫖计, and OpenRouter; 173 deals in stock on 2026-12-08
- Built with Muse as a live Space app

### 3. Hotel Management System Demo / 酒店管理系统

A complete hotel PMS demo: front desk, restaurant, meeting teams, and business printing, with separate accounts and permissions per department.

- 5 department accounts: front desk, restaurant, meetings, business center, finance / manager
- Restaurant orders, meeting charges, and printing can all be billed to the same room or the same team account; front desk settles the unified bill
- Guest profiles with ID, membership, history and preferences; room prices by type (rack / member / corporate / OTA, weekday / weekend)
- Demo data: 32 rooms, 2 teams, one-click reset
- Built with Muse as a live Space app

## Earlier work

### Daily Morning Push (2022)

The original project in this repo: a WeChat test-account push that sends a daily morning message. `main.py` and `requirements.txt` from that project are still in this repo. The original Chinese README for it is preserved in git history (initial commit, 2022-08-21).

## Contact

- GitHub: https://github.com/1daixu
- Building with Grok, Muse, and real front-desk feedback.
