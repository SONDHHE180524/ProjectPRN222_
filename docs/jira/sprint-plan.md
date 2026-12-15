# Jira plan - 4 Sprints

Repo: `SONDHHE180524/ProjectPRN222`
Branch TV6: `feature/andxhe173292-devops-qa`

| Sprint | Thời gian | Mục tiêu | Epic chính |
|---|---|---|---|
| Sprint 1 | Tuần 1 | Auth/Security (TV1): login RBAC, TOTP 2FA, IP whitelist, audit | `ADMIN-1` |
| Sprint 2 | Tuần 2 | Moderation (TV2): Users, Products, Categories | `ADMIN-2` |
| Sprint 3 | Tuần 3 | Orders/Disputes/Returns/Reviews/Notifications/Audit (TV3-5) | `ADMIN-3` |
| Sprint 4 | Tuần 4 | DevOps/QA (TV6): rate limit, CI/CD, Docker, Nginx, JMeter, K8s | `ADMIN-4` |

## Epic TV6 - ADMIN-4

| Key | Task | Definition of Done |
|---|---|---|
| ADMIN-41 | Rate limiting login/email | 429 response when over limit; covered byJMeter |
| ADMIN-42 | GitHub Actions CI/CD | Build + test xanh; image pushed on `main` |
| ADMIN-43 | Docker + Nginx load balance | 2 web containers; `/health` ok when one instance stops |
| ADMIN-44 | JMeter load & security test | `/health`, `/Account/Login`; spam login expects 429 |
| ADMIN-45 | Kubernetes zero downtime | `maxUnavailable: 0`; rolling update không drop request |
| ADMIN-46 | Jira burndown evidence | 4 sprint burndown screenshots |

> Link Jira board: thay bằng URL thực của team trước khi nộp.
