// Thin fetch wrapper: JSON in and out, ETag/If-Match, ProblemDetails turned into a readable error.

export class ApiError extends Error {
  status: number;
  problem: unknown;

  constructor(status: number, message: string, problem: unknown) {
    super(message);
    this.status = status;
    this.problem = problem;
  }
}

export interface ApiResult<T> {
  data: T;
  etag: string | null;
  status: number;
  serverTiming: string | null;
}

interface Options {
  body?: unknown;
  ifMatch?: string | null;
}

export async function request<T>(method: string, path: string, options: Options = {}): Promise<ApiResult<T>> {
  const headers: Record<string, string> = {};
  if (options.body !== undefined) headers['Content-Type'] = 'application/json';
  if (options.ifMatch) headers['If-Match'] = options.ifMatch;

  const response = await fetch(path, {
    method,
    headers,
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
  });

  const text = await response.text();
  const json = text ? JSON.parse(text) : null;

  if (!response.ok) throw new ApiError(response.status, describeProblem(response.status, json), json);

  return {
    data: json as T,
    etag: response.headers.get('ETag'),
    status: response.status,
    serverTiming: response.headers.get('Server-Timing'),
  };
}

export const get = <T>(path: string) => request<T>('GET', path);

function describeProblem(status: number, problem: any): string {
  if (!problem) return `HTTP ${status}`;
  const parts = [`${status} ${problem.title ?? ''}`.trim()];
  if (problem.detail) parts.push(problem.detail);
  if (problem.errors) {
    for (const [field, messages] of Object.entries(problem.errors as Record<string, string[]>))
      parts.push(`${field}: ${messages.join(', ')}`);
  }
  return parts.join(' | ');
}

export function errorText(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}

export function query(params: Record<string, string | number | undefined | null>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params))
    if (value !== undefined && value !== null && value !== '') search.set(key, String(value));
  const text = search.toString();
  return text ? `?${text}` : '';
}
