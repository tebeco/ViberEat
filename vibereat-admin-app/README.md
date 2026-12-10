# ViberEat backoffice

A Next.js App Router application. Run `npm ci` and `npm run dev`, or start the repository’s Aspire AppHost. `npm run lint` and `npm run build` verify the scaffold.

The backoffice uses the `admins` realm of `ViberEatAuthority`; its protected server-side session, invitation flows and calls to `ViberEaters.Admin` are tracked in [#36](https://github.com/tebeco/ViberEat/issues/36). The starter does not expose admin data. Node.js telemetry is initialized in `src/instrumentation.ts` with service name `vibereat-admin-app`.
