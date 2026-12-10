# ViberEat inbox

`vibereat-emails-app` is a standalone Vite React/TypeScript application. Run `npm ci` and `npm run dev`, or start the repository’s Aspire AppHost. Run `npm run lint` and `npm run build` before submitting changes.

Sign in to `ViberEatAuthority/realms/emails`; use your consumer or admin login through the realm’s broker, without a mailbox password. The inbox accepts only this realm’s token for the inbox audience. This shell contains no account data or privileged operations. Authentication and the complete workflow are tracked in [#30](https://github.com/tebeco/ViberEat/issues/30).
