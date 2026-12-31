import test from "node:test";
import assert from "node:assert/strict";
import { resolveApiConfig } from "../src/apiConfig.ts";
test("local default is allowed", () => assert.equal(resolveApiConfig(undefined, "localhost").baseUrl, "http://localhost:8080"));
test("hosted missing config fails closed", () => assert.equal(resolveApiConfig(undefined, "demo.example").baseUrl, null));
test("hosted loopback fails closed", () => assert.equal(resolveApiConfig("https://localhost:8080", "demo.example").baseUrl, null));
test("hosted insecure HTTP fails closed", () => assert.equal(resolveApiConfig("http://api.example", "demo.example").baseUrl, null));
test("trailing slash is normalized", () => assert.equal(resolveApiConfig(" https://api.example/ ", "demo.example").baseUrl, "https://api.example"));
test("credentials and query are rejected", () => {
  for (const url of ["https://user:pass@api.example", "https://api.example?q=1", "https://api.example#x", "bad"])
    assert.equal(resolveApiConfig(url, "demo.example").baseUrl, null);
});

