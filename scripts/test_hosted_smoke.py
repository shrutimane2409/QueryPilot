import json
import unittest
from hosted_smoke import origin, run

API = "https://api.example.com"
FRONTEND = "https://demo.example.com"
class SmokeTests(unittest.TestCase):
    def responses(self, missing_cors=False, rejected=False):
        calls = []
        def send(url, method, headers, payload, timeout):
            calls.append((url, method, payload))
            h = {"access-control-allow-origin": FRONTEND}
            if url.endswith("/health"): return 200, {} if missing_cors else h, b"Healthy"
            if method == "OPTIONS":
                return 204, {**h, "access-control-allow-methods":"POST,GET",
                             "access-control-allow-headers":"Content-Type"}, b""
            if url.endswith("/ask"):
                assert payload["dryRun"] is True
                return 200,h,json.dumps({"approved":True,"sql":"SELECT 1","result":None}).encode()
            if "/*" in payload["sql"]: return (200 if rejected else 403),h,b""
            return 200,h,b'{"rowCount":1,"rows":[{"smoke_value":1}]}'
        return send, calls
    def test_all_checks(self):
        send,calls = self.responses()
        report = run(API,FRONTEND,send)
        self.assertTrue(report["passed"])
        self.assertEqual(len(calls),5)
        self.assertNotIn("smoke_value",json.dumps(report))
    def test_missing_cors_stops_before_query(self):
        send,calls=self.responses(missing_cors=True)
        self.assertFalse(run(API,FRONTEND,send)["passed"])
        self.assertEqual(len(calls),1)
    def test_missing_policy_rejection_fails(self):
        send,_=self.responses(rejected=True)
        self.assertFalse(run(API,FRONTEND,send)["passed"])
    def test_origin_rejects_credentials_and_http(self):
        for value in ("http://api.example.com","https://u:p@api.example.com","https://api.example.com/?key=1","https://localhost"):
            with self.assertRaises(ValueError): origin(value)

if __name__=="__main__":
    unittest.main()
