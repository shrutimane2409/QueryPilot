import { useEffect, useMemo, useState } from "react";
import {
  AlertTriangle,
  ArrowRight,
  BookOpen,
  Check,
  ChevronDown,
  Clock3,
  Copy,
  Database,
  ExternalLink,
  History,
  KeyRound,
  Lightbulb,
  Menu,
  Play,
  Plus,
  RefreshCw,
  Search,
  ShieldCheck,
  Sparkles,
  Table2,
  Trash2,
  X,
  XCircle,
  Zap,
} from "lucide-react";
import { api, apiConfig, AskResponse, ErrorResponse, ExplanationResponse, Memory, QueryResult } from "./api";

type View = "workspace" | "explain" | "errors" | "memory";

const examples = [
  "Show me all customers from Ireland",
  "How many customers are there from each country?",
  "Show me all orders with the customer name",
  "Using a CTE, find all customers from Ireland",
];

function App() {
  const [view, setView] = useState<View>("workspace");
  const [mobileNav, setMobileNav] = useState(false);
  const [prompt, setPrompt] = useState("");
  const [sql, setSql] = useState("");
  const [result, setResult] = useState<QueryResult | null>(null);
  const [askResponse, setAskResponse] = useState<AskResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [explaining, setExplaining] = useState(false);
  const [explanation, setExplanation] = useState<ExplanationResponse | null>(null);
  const [errorText, setErrorText] = useState("");
  const [errorSql, setErrorSql] = useState("");
  const [errorLoading, setErrorLoading] = useState(false);
  const [errorResponse, setErrorResponse] = useState<ErrorResponse | null>(null);
  const [memories, setMemories] = useState<Memory[]>([]);
  const [memoryWritesAllowed, setMemoryWritesAllowed] = useState(false);
  const [toast, setToast] = useState<string | null>(null);

  const [health, setHealth] = useState("checking");
  const [healthAttempt, setHealthAttempt] = useState(0);
  const [requestError, setRequestError] = useState<string | null>(null);

  useEffect(() => {
    if (!apiConfig.baseUrl) { setHealth("unconfigured"); return; }
    let active = true;
    setHealth("checking");
    api.health().then(() => { if (active) setHealth("reachable"); })
      .catch(() => { if (active) setHealth("unreachable"); });
    return () => { active = false; };
  }, [healthAttempt]);

  const showToast = (message: string) => {
    setToast(message);
    window.setTimeout(() => setToast(null), 2500);
  };

  useEffect(() => {
    if (view === "memory") {
      let active = true;
      setMemoryWritesAllowed(false);
      api.memories().then(items => { if (active) setMemories(items); }).catch(() => { if (active) showToast("Could not load memory entries."); });
      api.memoryCapabilities().then(c => { if (active) setMemoryWritesAllowed(c.writesAllowed === true); }).catch(() => { if (active) setMemoryWritesAllowed(false); });
      return () => { active = false; };
    }
  }, [view]);

  const title = {
    workspace: "Query workspace",
    explain: "SQL explainer",
    errors: "Error resolver",
    memory: "AI memory",
  }[view];

  async function ask() {
    if (prompt.trim().length < 3 || loading) return;
    setLoading(true);
    setAskResponse(null);
    setExplanation(null);
    setRequestError(null);
    setSql("");
    setResult(null);
    try {
      const response = await api.ask(prompt.trim());
      setAskResponse(response);
      setSql(response.sql);
      setResult(response.result);
      if (!response.approved) showToast("Query blocked by the safety engine.");
    } catch (error) {
      setRequestError(error instanceof Error ? error.message : "Something went wrong.");
    } finally {
      setLoading(false);
    }
  }

  async function executeSql() {
    if (sql.trim().length < 3 || loading) return;
    setLoading(true);
    setRequestError(null);
    setResult(null);
    setAskResponse(null);
    try {
      const response = await api.execute(sql);
      setResult(response);
      setAskResponse({ approved: true, blockReason: null, result: response, sql });
      showToast("Query executed safely.");
    } catch (error) {
      setRequestError(error instanceof Error ? error.message : "SQL execution failed.");
    } finally {
      setLoading(false);
    }
  }

  async function explainSql() {
    if (sql.trim().length < 3 || explaining) return;
    setExplaining(true);
    try {
      setExplanation(await api.explain(sql));
    } catch (error) {
      showToast(error instanceof Error ? error.message : "Could not explain SQL.");
    } finally {
      setExplaining(false);
    }
  }

  async function resolveError() {
    if (!errorText.trim() || errorLoading) return;
    setErrorLoading(true);
    try {
      setErrorResponse(await api.explainError(errorText, errorSql || undefined));
    } catch (error) {
      showToast(error instanceof Error ? error.message : "Could not resolve the error.");
    } finally {
      setErrorLoading(false);
    }
  }

  async function deleteMemory(id: number) {
    try {
      await api.deleteMemory(id);
      setMemories((items) => items.filter((item) => item.id !== id));
      showToast("Memory entry deleted.");
    } catch {
      showToast("Could not delete memory.");
    }
  }

  async function copySql() {
    if (!sql) return;
    await navigator.clipboard.writeText(sql);
    showToast("SQL copied to clipboard.");
  }

  function selectExample(value: string) {
    setPrompt(value);
    setView("workspace");
    setMobileNav(false);
  }

  return (
    <div className="app-shell">
      <div className="ambient ambient-one" />
      <div className="ambient ambient-two" />

      <aside className={`sidebar ${mobileNav ? "open" : ""}`}>
        <div className="brand">
          <div className="brand-mark"><Sparkles size={19} /></div>
          <div>
            <div className="brand-name">QueryPilot</div>
            <div className="brand-tag">AI database copilot</div>
          </div>
        </div>

        <nav className="nav">
          <NavItem active={view === "workspace"} icon={<Zap size={17} />} label="Workspace" onClick={() => { setView("workspace"); setMobileNav(false); }} />
          <NavItem active={view === "explain"} icon={<BookOpen size={17} />} label="SQL Explainer" onClick={() => { setView("explain"); setMobileNav(false); }} />
          <NavItem active={view === "errors"} icon={<AlertTriangle size={17} />} label="Error Resolver" onClick={() => { setView("errors"); setMobileNav(false); }} />
          <NavItem active={view === "memory"} icon={<KeyRound size={17} />} label="AI Memory" onClick={() => { setView("memory"); setMobileNav(false); }} />
        </nav>

        <div className="sidebar-bottom">
          <div className="connection-card">
            <div className={`status-dot ${health === "reachable" ? "" : "status-dot-muted"}`} />
            <div>
              <strong>{apiConfig.isLocal ? "Local environment" : "Hosted demo"}</strong>
              <span>{apiConfig.baseUrl ? "Configured API" : "API URL required"}</span>
            </div>
          </div>
          <div className="version">QueryPilot v1.0 · .NET 8</div>
        </div>
      </aside>

      {mobileNav && <button className="mobile-backdrop" onClick={() => setMobileNav(false)} aria-label="Close menu" />}

      <main className="main">
        <header className="topbar">
          <button className="icon-btn mobile-menu" onClick={() => setMobileNav(true)} aria-label="Open menu"><Menu size={20} /></button>
          <div className="breadcrumbs"><span>QueryPilot</span><ArrowRight size={14} /><strong>{title}</strong></div>
          <div className="top-actions">
            <div className="live-pill" role="status"><span className={`status-dot ${health === "reachable" ? "" : "status-dot-muted"}`} /> {health === "reachable" ? "API reachable" : health === "checking" ? "Checking API…" : health === "unconfigured" ? "API not configured" : "API unreachable"}</div>
            {apiConfig.baseUrl && health !== "checking" && <button className="icon-btn" onClick={() => setHealthAttempt(n => n + 1)} title="Recheck API" aria-label="Recheck API">↻</button>}
            {apiConfig.isLocal && apiConfig.baseUrl && <a href={`${apiConfig.baseUrl}/swagger`} target="_blank" rel="noreferrer" className="icon-btn" title="Open Swagger"><ExternalLink size={17} /></a>}
          </div>
        </header>

        <section className="page">
          {(apiConfig.error || requestError || health === "unreachable") && <div className="api-notice" role="alert">{apiConfig.error || requestError || "API health check failed. It may be starting up, unavailable, or blocked by CORS. Recheck API or try your query again."}</div>}
          {view === "workspace" && (
            <Workspace
              prompt={prompt}
              setPrompt={setPrompt}
              sql={sql}
              setSql={setSql}
              result={result}
              askResponse={askResponse}
              loading={loading}
              explanation={explanation}
              explaining={explaining}
              ask={ask}
              executeSql={executeSql}
              explainSql={explainSql}
              copySql={copySql}
              selectExample={selectExample}
              examples={examples}
            />
          )}
          {view === "explain" && (
            <ExplainView sql={sql} setSql={setSql} explanation={explanation} loading={explaining} onExplain={explainSql} />
          )}
          {view === "errors" && (
            <ErrorView errorText={errorText} setErrorText={setErrorText} errorSql={errorSql} setErrorSql={setErrorSql} response={errorResponse} loading={errorLoading} onResolve={resolveError} />
          )}
          {view === "memory" && <MemoryView memories={memories} writesAllowed={memoryWritesAllowed} onDelete={deleteMemory} onCreated={(memory) => setMemories((items) => [memory, ...items])} />}
        </section>
      </main>

      {toast && <div className="toast"><Check size={16} /> {toast}</div>}
    </div>
  );
}

function NavItem({ active, icon, label, onClick }: { active: boolean; icon: React.ReactNode; label: string; onClick: () => void }) {
  return <button className={`nav-item ${active ? "active" : ""}`} onClick={onClick}>{icon}<span>{label}</span>{active && <span className="nav-active-line" />}</button>;
}

function Workspace(props: {
  prompt: string; setPrompt: (v: string) => void; sql: string; setSql: (v: string) => void;
  result: QueryResult | null; askResponse: AskResponse | null; loading: boolean;
  explanation: ExplanationResponse | null; explaining: boolean; ask: () => void; executeSql: () => void;
  explainSql: () => void; copySql: () => void; selectExample: (v: string) => void; examples: string[];
}) {
  const { prompt, setPrompt, sql, setSql, result, askResponse, loading, explanation, explaining, ask, executeSql, explainSql, copySql, selectExample, examples } = props;
  const blocked = askResponse && !askResponse.approved;

  return (
    <>
      <div className="hero-row">
        <div>
          <div className="eyebrow"><Sparkles size={14} /> NATURAL LANGUAGE → SAFE SQL</div>
          <h1>Ask your database<br /><span>anything.</span></h1>
          <p className="hero-copy">Turn plain-English questions into validated PostgreSQL queries, execute them safely, and understand the result.</p>
        </div>
        <div className="hero-badge"><ShieldCheck size={18} /><div><strong>Safe SQL Engine</strong><span>Read-only by design</span></div></div>
      </div>

      <div className="composer card">
        <div className="card-label"><span>YOUR QUESTION</span><span className="shortcut">⌘ ↵ to run</span></div>
        <textarea
          value={prompt}
          onChange={(e) => setPrompt(e.target.value)}
          onKeyDown={(e) => { if ((e.metaKey || e.ctrlKey) && e.key === "Enter") ask(); }}
          placeholder="e.g. Show me all customers from Ireland"
          rows={3}
        />
        <div className="composer-footer">
          <div className="example-row">
            <span>Try:</span>
            {examples.slice(0, 2).map((item) => <button key={item} onClick={() => selectExample(item)}>{item}</button>)}
          </div>
          <button className="primary-btn" disabled={loading || prompt.trim().length < 3} onClick={ask}>
            {loading ? <RefreshCw className="spin" size={17} /> : <Sparkles size={17} />}
            {loading ? "Thinking..." : "Generate & run"}
          </button>
        </div>
      </div>

      <div className="workspace-grid">
        <section className="card sql-card">
          <div className="section-heading">
            <div><span className="section-kicker">GENERATED QUERY</span><h2>SQL</h2></div>
            <div className="section-actions">
              {sql && <button className="ghost-btn" onClick={copySql}><Copy size={15} /> Copy</button>}
              <button className="ghost-btn" disabled={!sql || explaining} onClick={explainSql}><BookOpen size={15} /> {explaining ? "Explaining..." : "Explain"}</button>
            </div>
          </div>
          <div className="editor">
            <div className="editor-top"><span><i /> PostgreSQL</span><span>{sql ? `${sql.split("\n").length} lines` : "Waiting for a query"}</span></div>
            <textarea value={sql} onChange={(e) => setSql(e.target.value)} placeholder="Generated SQL will appear here..." spellCheck={false} />
            {sql && <button className="execute-float" onClick={executeSql} disabled={loading}><Play size={14} fill="currentColor" /> Execute</button>}
          </div>
          {blocked && <div className="blocked-box"><XCircle size={18} /><div><strong>Query blocked</strong><p>{askResponse.blockReason}</p></div></div>}
          {explanation && <ExplanationCard explanation={explanation} />}
        </section>

        <section className="card results-card">
          <div className="section-heading">
            <div><span className="section-kicker">DATABASE OUTPUT</span><h2>Results</h2></div>
            {result && <div className="result-meta"><span>{result.rowCount} rows</span><span><Clock3 size={13} /> {result.executionTimeMs} ms</span></div>}
          </div>
          {result ? <ResultsTable result={result} /> : <EmptyResults />}
        </section>
      </div>

      <div className="feature-strip">
        <Feature icon={<ShieldCheck />} title="Validated" text="Only approved read queries reach the database." />
        <Feature icon={<Database />} title="PostgreSQL native" text="Real schema context and live database results." />
        <Feature icon={<Sparkles />} title="AI-assisted SQL" text="Generate SQL using the configured backend model." />
      </div>
    </>
  );
}

function Feature({ icon, title, text }: { icon: React.ReactNode; title: string; text: string }) {
  return <div className="feature"><div className="feature-icon">{icon}</div><div><strong>{title}</strong><span>{text}</span></div></div>;
}

function EmptyResults() {
  return <div className="empty-state"><div className="empty-icon"><Table2 size={22} /></div><h3>No results yet</h3><p>Ask a question above and QueryPilot will execute the approved SQL here.</p></div>;
}

function ResultsTable({ result }: { result: QueryResult }) {
  return (
    <div className="table-wrap">
      {result.truncated && <div className="truncated"><AlertTriangle size={14} /> Results were truncated by the server row limit.</div>}
      <table>
        <thead><tr>{result.columns.map((column) => <th key={column}>{column}</th>)}</tr></thead>
        <tbody>
          {result.rows.map((row, index) => <tr key={index}>{result.columns.map((column) => <td key={column}>{formatValue(row[column])}</td>)}</tr>)}
        </tbody>
      </table>
      {result.rows.length === 0 && <div className="table-empty">Query executed successfully, but returned no rows.</div>}
    </div>
  );
}

function formatValue(value: unknown) {
  if (value === null || value === undefined) return <span className="null-value">NULL</span>;
  if (typeof value === "boolean") return value ? "true" : "false";
  if (typeof value === "object") return JSON.stringify(value);
  return String(value);
}

function ExplanationCard({ explanation }: { explanation: ExplanationResponse }) {
  return <div className="explanation"><div className="explanation-title"><Lightbulb size={16} /> Plain-English explanation</div><p>{explanation.summary}</p><ol>{explanation.steps.map((step, i) => <li key={i}><span>{i + 1}</span>{step}</li>)}</ol></div>;
}

function ExplainView({ sql, setSql, explanation, loading, onExplain }: { sql: string; setSql: (v: string) => void; explanation: ExplanationResponse | null; loading: boolean; onExplain: () => void }) {
  return <ToolPage icon={<BookOpen />} eyebrow="UNDERSTAND SQL" title="Make SQL readable." subtitle="Paste any SQL query and get a clear, plain-English explanation of what it does.">
    <div className="tool-grid">
      <div className="card tool-editor"><div className="card-label"><span>SQL QUERY</span><span>PostgreSQL</span></div><textarea value={sql} onChange={(e) => setSql(e.target.value)} placeholder="Paste SQL here..." spellCheck={false} /><button className="primary-btn" onClick={onExplain} disabled={loading || sql.trim().length < 3}>{loading ? "Analysing..." : "Explain query"} <ArrowRight size={16} /></button></div>
      <div className="card tool-output">{explanation ? <ExplanationCard explanation={explanation} /> : <EmptyTool icon={<Lightbulb />} title="Your explanation will appear here" text="QueryPilot breaks the SQL into understandable steps." />}</div>
    </div>
  </ToolPage>;
}

function ErrorView({ errorText, setErrorText, errorSql, setErrorSql, response, loading, onResolve }: { errorText: string; setErrorText: (v: string) => void; errorSql: string; setErrorSql: (v: string) => void; response: ErrorResponse | null; loading: boolean; onResolve: () => void }) {
  return <ToolPage icon={<AlertTriangle />} eyebrow="DEBUG WITH AI" title="Turn database errors into fixes." subtitle="Give QueryPilot a PostgreSQL error and optional SQL. It will explain the problem and suggest a fix.">
    <div className="tool-grid">
      <div className="card tool-editor">
        <div className="card-label"><span>DATABASE ERROR</span></div>
        <textarea value={errorText} onChange={(e) => setErrorText(e.target.value)} placeholder="e.g. column &quot;customer_name&quot; does not exist" rows={5} />
        <div className="card-label sql-label"><span>OPTIONAL SQL</span></div>
        <textarea value={errorSql} onChange={(e) => setErrorSql(e.target.value)} placeholder="Paste the query that produced the error..." spellCheck={false} />
        <button className="primary-btn" onClick={onResolve} disabled={loading || !errorText.trim()}>{loading ? "Resolving..." : "Resolve error"} <ArrowRight size={16} /></button>
      </div>
      <div className="card tool-output">{response ? <ErrorResult response={response} /> : <EmptyTool icon={<Lightbulb />} title="No error analysis yet" text="Your diagnosis and suggested SQL will appear here." />}</div>
    </div>
  </ToolPage>;
}

function ErrorResult({ response }: { response: ErrorResponse }) {
  return <div className="error-result"><div className="output-label"><ShieldCheck size={15} /> DIAGNOSIS</div><p className="diagnosis">{response.explanation}</p><div className="output-label"><Check size={15} /> SUGGESTED FIXES</div><ul>{response.suggestedFixes.map((fix, i) => <li key={i}>{fix}</li>)}</ul>{response.suggestedSql && <div className="suggested-sql"><div className="output-label">SUGGESTED SQL</div><pre>{response.suggestedSql}</pre></div>}</div>;
}

function EmptyTool({ icon, title, text }: { icon: React.ReactNode; title: string; text: string }) {
  return <div className="empty-tool"><div className="empty-icon">{icon}</div><h3>{title}</h3><p>{text}</p></div>;
}

function ToolPage({ icon, eyebrow, title, subtitle, children }: { icon: React.ReactNode; eyebrow: string; title: string; subtitle: string; children: React.ReactNode }) {
  return <><div className="tool-hero"><div className="tool-icon">{icon}</div><div><div className="eyebrow">{eyebrow}</div><h1>{title}</h1><p>{subtitle}</p></div></div>{children}</>;
}

function MemoryView({ memories, writesAllowed, onDelete, onCreated }: { memories: Memory[]; writesAllowed: boolean; onDelete: (id: number) => void; onCreated: (memory: Memory) => void }) {
  const [open, setOpen] = useState(false);
  return <><div className="tool-hero"><div className="tool-icon"><KeyRound /></div><div><div className="eyebrow">CONTEXT FOR YOUR AI</div><h1>AI memory.</h1><p>{writesAllowed ? "Store business rules, naming conventions, and schema context that help QueryPilot generate better SQL." : "Shared demo memory is read-only. Entries are not private or user-specific."}</p></div>{writesAllowed && <button className="primary-btn hero-action" onClick={() => setOpen(true)}><Plus size={16} /> Add memory</button>}</div>
    <div className="memory-grid">{memories.length === 0 ? <div className="card memory-empty"><EmptyTool icon={<KeyRound />} title="No memory entries yet" text={writesAllowed ? "Add your first business rule or schema note." : "No shared demo entries are available."} />{writesAllowed && <button className="ghost-btn" onClick={() => setOpen(true)}><Plus size={15} /> Add memory</button>}</div> : memories.map((memory) => <div className="card memory-card" key={memory.id}><div className="memory-head"><span className="tag">{memory.category || "general"}</span>{writesAllowed && <button className="icon-btn danger" onClick={() => onDelete(memory.id)} aria-label="Delete memory"><Trash2 size={15} /></button>}</div><h3>{memory.key}</h3><p>{memory.value}</p>{memory.notes && <small>{memory.notes}</small>}</div>)}</div>
    {open && writesAllowed && <MemoryModal onClose={() => setOpen(false)} onCreated={(memory) => { onCreated(memory); setOpen(false); }} />}
  </>;
}

function MemoryModal({ onClose, onCreated }: { onClose: () => void; onCreated: (memory: Memory) => void }) {
  const [category, setCategory] = useState("business-rule");
  const [key, setKey] = useState("");
  const [value, setValue] = useState("");
  const [notes, setNotes] = useState("");
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);

  async function save() {
    if (!key.trim() || !value.trim()) return;
    setSaving(true);
    setSaveError(null);
    try { onCreated(await api.createMemory({ category, key, value, notes })); } catch (error) { setSaveError(error instanceof Error ? error.message : "Could not save memory."); } finally { setSaving(false); }
  }

  return <div className="modal-backdrop"><div className="modal card"><button className="modal-close" onClick={onClose}><X size={18} /></button><div className="eyebrow">NEW MEMORY</div><h2>Teach QueryPilot something.</h2><p>Add context the AI can reuse across queries.</p><label>Category<input value={category} onChange={(e) => setCategory(e.target.value)} /></label><label>Key<input value={key} onChange={(e) => setKey(e.target.value)} placeholder="e.g. customer_status" /></label><label>Value<textarea value={value} onChange={(e) => setValue(e.target.value)} placeholder="e.g. Active customers have status = 'active'" /></label><label>Notes <span className="muted">(optional)</span><input value={notes} onChange={(e) => setNotes(e.target.value)} /></label>{saveError && <p className="api-notice" role="alert">{saveError}</p>}<div className="modal-actions"><button className="ghost-btn" onClick={onClose}>Cancel</button><button className="primary-btn" disabled={saving || !key.trim() || !value.trim()} onClick={save}>{saving ? "Saving..." : "Save memory"}</button></div></div></div>;
}

export default App;


