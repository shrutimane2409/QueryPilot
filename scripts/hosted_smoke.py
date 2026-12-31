"""Read-only, bounded hosted demo smoke check. No secrets, no row values in report."""
import argparse
import json
import time
from datetime import datetime, timezone
from urllib.error import HTTPError, URLError
from urllib.parse import urlsplit
from urllib.request import HTTPRedirectHandler, Request, build_opener

MAX_BYTES = 65536

def origin(value):
    p = urlsplit(value)
    if (p.scheme != "https" or not p.hostname or p.username or p.password or
            p.query or p.fragment or p.path not in ("", "/")):
        raise ValueError("Provide a public HTTPS origin with no path, credentials or query")
    if p.hostname in ("localhost", "127.0.0.1", "::1", "0.0.0.0"):
        raise ValueError("Use only the intended public demo origin")
    return f"https://{p.netloc}"

class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None

def request(url, method, headers, payload, timeout):
    data = None if payload is None else json.dumps(payload).encode()
    req = Request(url, data=data, headers=headers, method=method)
    try:
        response = build_opener(NoRedirect()).open(req, timeout=timeout)
    except HTTPError as exc:
        response = exc
    with response:
        body = response.read(MAX_BYTES + 1)
        if len(body) > MAX_BYTES:
            raise ValueError("Response exceeds bounded smoke-test size")
        return response.status, {k.lower(): v for k, v in response.headers.items()}, body

def json_body(body):
    value = json.loads(body)
    if not isinstance(value, dict):
        raise ValueError("Expected object")
    return value

def run(api, frontend, send=request):
    api, frontend = origin(api), origin(frontend)
    results = []
    def check(name, path, method, headers, payload, verify, timeout=60):
        start = time.monotonic()
        try:
            status, received, body = send(api + path, method, headers, payload, timeout)
            passed = bool(verify(status, received, body))
            results.append({"name": name, "passed": passed, "http_status": status,
                            "elapsed_ms": round((time.monotonic()-start)*1000)})
        except (URLError, OSError, ValueError, TypeError, KeyError) as exc:
            results.append({"name": name, "passed": False, "error_type": type(exc).__name__})
        return results[-1]["passed"]
    hdr = {"Origin": frontend, "Content-Type": "application/json"}
    health = check("health", "/health", "GET", {"Origin": frontend}, None,
                   lambda s,h,b: s == 200 and b.strip() == b"Healthy" and
                   h.get("access-control-allow-origin") == frontend)
    if health:
        cors = check("cors_preflight", "/api/query/ask", "OPTIONS",
                     {"Origin": frontend, "Access-Control-Request-Method": "POST",
                      "Access-Control-Request-Headers": "content-type"}, None,
                     lambda s,h,b: s in (200,204) and h.get("access-control-allow-origin") == frontend
                     and "post" in [v.strip().lower() for v in h.get("access-control-allow-methods","").split(",")]
                     and "content-type" in [v.strip().lower() for v in h.get("access-control-allow-headers","").split(",")])
        if cors:
            def constant_ok(s,h,b):
                if s != 200 or h.get("access-control-allow-origin") != frontend: return False
                x = json_body(b)
                return x.get("rowCount") == 1 and x.get("rows") == [{"smoke_value": 1}]
            check("readonly_execution", "/api/query/execute", "POST", hdr,
                  {"sql": "SELECT 1 AS smoke_value"}, constant_ok)
            check("harmless_policy_rejection", "/api/query/execute", "POST", hdr,
                  {"sql": "SELECT 1 /* smoke */"}, lambda s,h,b: s == 403)
            def dry_ok(s,h,b):
                if s != 200 or h.get("access-control-allow-origin") != frontend: return False
                x = json_body(b)
                return x.get("approved") is True and x.get("result") is None and bool(x.get("sql"))
            check("ai_dry_run", "/api/query/ask", "POST", hdr,
                  {"prompt": "Return one row with integer 1 as smoke_value, without using any table.", "dryRun": True},
                  dry_ok, 90)
    return {"scope": "constant SELECT and non-executing AI dry run; no real records",
            "checked_utc": datetime.now(timezone.utc).isoformat(), "api_origin": api,
            "frontend_origin": frontend, "checks": results,
            "passed": len(results) == 5 and all(x["passed"] for x in results)}

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--api", required=True)
    p.add_argument("--frontend", required=True)
    args = p.parse_args()
    try:
        report = run(args.api, args.frontend)
    except ValueError as exc:
        p.error(str(exc))
    print(json.dumps(report, indent=2))
    raise SystemExit(0 if report["passed"] else 1)

if __name__ == "__main__":
    main()
