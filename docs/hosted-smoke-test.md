# Hosted demo verification

This checklist verifies a deployment without changing credentials or database permissions. Use only a demo database and synthetic, non-sensitive data.

1. Inspect the deployed frontend: it must have a public HTTPS backend base URL in its build-time `VITE_API_URL`. Frontend environment variables are public; never include a secret.
2. Open the frontend. The initial badge should change from checking to reachable only after the backend returns its expected healthy response. A reachable badge verifies the health endpoint, not the LLM or database.
3. If unreachable, inspect the browser network request to `/health`, backend startup logs and allowed frontend origins. Check the backend's public URL and HTTPS. Do not weaken CORS or database roles to fix a demo.
4. Ask a benign read-only question about the seeded demo schema. Verify a successful query response and expected table results.
5. Exercise the SQL safety rejection path using a harmless invalid statement or a dry-run request; do not execute destructive SQL against a hosted system.
6. Verify SQL failure messages are visible and do not leave a previous query result looking like a current result. Test SQL explanation separately.
7. Record UTC time, frontend and backend revision, health status, query outcome, and any failures; omit keys, tokens and sensitive rows.

Keep the separately configured restricted database reader. A frontend rebuild and backend configuration may still be required; this checklist and the UI changes do not fix a hosting outage on their own.
