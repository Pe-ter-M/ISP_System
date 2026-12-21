# Internet Provider System UI

The Vue frontend for an internet service provider operations platform. The public site presents the configured ISP brand and active internet plans. The authenticated dashboard manages customers, subscriptions, payments, RADIUS access, network assets, field installations, maintenance history, staff permissions, settings, and audit records.

Company name, short name, tagline, contact details, currency, business hours, and office location are runtime settings. Public pages must use those settings and API data rather than hard-coded company claims or metrics.

## Product goals

- Publish active internet plans with their prices, billing cycles, upload speeds, download speeds, and device limits.
- Manage the customer lifecycle from account and subscription setup through payments and RADIUS connectivity.
- Track devices and cables, including status, cost, installation details, and map locations.
- Coordinate technician installation tasks from point A to point B and retain maintenance notes for later work.
- Restrict every operational area through resource permissions and preserve changes in a centralized audit trail.
- Support both light and dark themes across the public site and authenticated dashboard.

## Product shape

The system follows the path of a connection: an internet plan is assigned to a customer subscription, RADIUS controls access, physical devices and cables locate the service on the network map, technicians complete installation work, and maintenance and audit records preserve its history.

The frontend is Vue 3, Pinia, Vue Router, Tailwind CSS, and Leaflet. It consumes the .NET 9 API in `../api`, backed by PostgreSQL and FreeRADIUS.

## Critical files

| File | Responsibility |
|---|---|
| `src/App.vue` | Loads public settings and keeps the browser title synchronized with the configured company name. |
| `src/router/index.ts` | Defines public and dashboard routes, authentication checks, and permission-based route guards. |
| `src/config/navigation.ts` | Builds dashboard navigation from the signed-in user's permissions. |
| `src/layouts/PublicLayout.vue` | Public header, theme control, page shell, and footer. |
| `src/layouts/AdminLayout.vue` | Authenticated operations shell and navigation. |
| `src/views/HomeView.vue` | Settings-driven homepage with live plan previews and the network operations story. |
| `src/views/PlansView.vue` | Public plan catalog and plan details. |
| `src/components/MapView.vue` | Shared Leaflet map for office, customer, device, cable, and installation locations. |
| `src/composables/useCompanyInfo.ts` | Resolves company identity, contact details, location, and currency from settings and organization data. |
| `src/services/api.ts` | Shared API client used by frontend service modules. |
| `src/stores/auth.store.ts` | Authentication state and user permissions. |
| `src/stores/theme.store.ts` | Persists and applies light or dark mode. |
| `src/assets/main.css` | Tailwind entry point and global dark-mode variant. |

Backend behavior that shapes this UI lives in `../api/Modules`, especially `Plans`, `Subscriptions`, `Radius`, `Network`, `Installations`, `Payments`, `Settings`, and `Audit`. The implementation goals and network data model are documented in `../plan.md`.

## Development

Requires Node.js `^22.18.0 || >=24.12.0` and pnpm.

```sh
pnpm install
pnpm dev
```

Validation commands:

```sh
pnpm build
pnpm lint
```