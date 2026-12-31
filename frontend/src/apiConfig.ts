export function resolveApiConfig(raw: string | undefined, hostname: string) {
  const local = ["localhost", "127.0.0.1", "[::1]", "::1"].includes(hostname.toLowerCase());
  const invalid = (error: string) => ({ baseUrl: null, error, isLocal: local });
  const value = raw?.trim() || (local ? "http://localhost:8080" : "");
  if (!value) return invalid("API URL is missing. Configure VITE_API_URL and redeploy the frontend.");
  try {
    const url = new URL(value);
    if (!["http:", "https:"].includes(url.protocol) || url.username || url.password || url.search || url.hash)
      return invalid("API URL must be an HTTP(S) base URL without credentials, query or fragment.");
    if (!local && (url.protocol !== "https:" || ["localhost", "127.0.0.1", "[::1]", "0.0.0.0"].includes(url.hostname)))
      return invalid("Hosted demos require a publicly reachable HTTPS API URL, not a local address.");
    return { baseUrl: url.href.replace(/\/+$/, ""), error: null, isLocal: local };
  } catch {
    return invalid("API URL is invalid. Configure a valid absolute URL and redeploy.");
  }
}

