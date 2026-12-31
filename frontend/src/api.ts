export type QueryResult = {
  columns: string[];
  rows: Record<string, unknown>[];
  rowCount: number;
  truncated: boolean;
  executionTimeMs: number;
};

export type AskResponse = {
  sql: string;
  approved: boolean;
  blockReason: string | null;
  result: QueryResult | null;
};

export type ExplanationResponse = {
  summary: string;
  steps: string[];
};

export type ErrorResponse = {
  explanation: string;
  suggestedFixes: string[];
  suggestedSql: string | null;
};

export type Memory = {
  id: number;
  category: string;
  key: string;
  value: string;
  notes: string | null;
  createdAt: string;
  updatedAt: string;
};

import { resolveApiConfig } from "./apiConfig";

export const apiConfig = resolveApiConfig(import.meta.env.VITE_API_URL, window.location.hostname);
function apiUrl(path: string) {
  if (!apiConfig.baseUrl) throw new Error(apiConfig.error ?? "API not configured.");
  return `${apiConfig.baseUrl}${path}`;
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const url = apiUrl(path);
  const headers = new Headers(init?.headers);
  if (init?.body && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");
  let response: Response;
  try {
    response = await fetch(url, { ...init, headers, signal: init?.signal ?? AbortSignal.timeout(90000) });
  } catch {
    throw new Error("Could not reach the API or the request timed out. Check hosting and CORS, then retry.");
  }

  if (!response.ok) {
    let message = `Request failed (${response.status})`;
    try {
      const body = await response.json();
      message = body?.message ?? body?.title ?? message;
    } catch {}
    throw new Error(message);
  }

  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}

export const api = {
  health: async () => {
    const response = await fetch(apiUrl("/health"), { signal: AbortSignal.timeout(60000), cache: "no-store" });
    if (!response.ok || (await response.text()).trim() !== "Healthy") throw new Error("API health check failed.");
  },
  ask: (prompt: string, dryRun = false) =>
    request<AskResponse>("/api/query/ask", {
      method: "POST",
      body: JSON.stringify({ prompt, dryRun }),
    }),

  generate: (prompt: string) =>
    request<{ sql: string; warning: string | null; generatedAt: string }>("/api/query/generate", {
      method: "POST",
      body: JSON.stringify({ prompt }),
    }),

  execute: (sql: string) =>
    request<QueryResult>("/api/query/execute", {
      method: "POST",
      body: JSON.stringify({ sql }),
    }),

  explain: (sql: string) =>
    request<ExplanationResponse>("/api/query/explain", {
      method: "POST",
      body: JSON.stringify({ sql }),
    }),

  explainError: (error: string, sql?: string) =>
    request<ErrorResponse>("/api/query/explain-error", {
      method: "POST",
      body: JSON.stringify({ error, sql }),
    }),

  memories: () => request<Memory[]>("/api/memory"),

  memoryCapabilities: () => request<{ writesAllowed: boolean }>("/api/memory/capabilities"),

  createMemory: (memory: { category: string; key: string; value: string; notes?: string }) =>
    request<Memory>("/api/memory", {
      method: "POST",
      body: JSON.stringify(memory),
    }),

  deleteMemory: (id: number) =>
    request<void>(`/api/memory/${id}`, { method: "DELETE" }),
};


