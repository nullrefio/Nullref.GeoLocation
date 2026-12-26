/** The one place the e2e web port is set. Arbitrary and fixed (standards section 26); never a framework default. */
export const WEB_PORT = Number(process.env.E2E_WEB_PORT ?? 47161)
export const BASE_URL = `http://127.0.0.1:${WEB_PORT}`
