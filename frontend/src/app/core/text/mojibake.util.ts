const SUSPICIOUS_FRAGMENTS = [
  '\u00e0\u00a4',
  '\u00e0\u00a5',
  '\u00e0\u00a6',
  '\u00e0\u00a8',
  '\u00e0\u00aa',
  '\u00e0\u00ab',
  '\u00e0\u00ac',
  '\u00e0\u00ae',
  '\u00e0\u00af',
  '\u00e0\u00b2',
  '\u00e0\u00b4',
  '\u00e2\u0080',
  '\u00e2\u0082',
  '\u00c2',
  '\u00c3',
] as const;

const INDIAN_SCRIPT_PATTERN = /[\u0900-\u0d7f]/;
const EXTENDED_UNICODE_PATTERN = /[^\u0000-\u00ff]/;
const REPLACEMENT_CHARACTER_PATTERN = /\ufffd/;
const MAX_REPAIR_PASSES = 3;

export function repairMojibakeText(value: string): string {
  if (!looksLikeMojibake(value)) {
    return value;
  }

  let current = value;
  let best = value;
  let bestScore = mojibakeScore(value);

  for (let pass = 0; pass < MAX_REPAIR_PASSES; pass += 1) {
    const decoded = decodeUtf8FromLatin1(current);
    if (!decoded || decoded === current || REPLACEMENT_CHARACTER_PATTERN.test(decoded)) {
      break;
    }

    const decodedScore = mojibakeScore(decoded);
    if (!isBetterDecodedValue(decoded, current, decodedScore, bestScore)) {
      break;
    }

    best = decoded;
    bestScore = decodedScore;
    current = decoded;

    if (!looksLikeMojibake(current)) {
      break;
    }
  }

  return best;
}

export function normalizeMojibakePayload<T>(value: T): T {
  if (typeof value === 'string') {
    return repairMojibakeText(value) as T;
  }

  if (Array.isArray(value)) {
    let changed = false;
    const next = value.map(item => {
      const normalized = normalizeMojibakePayload(item);
      changed ||= normalized !== item;
      return normalized;
    });

    return (changed ? next : value) as T;
  }

  if (!isPlainObject(value)) {
    return value;
  }

  let changed = false;
  const next: Record<string, unknown> = {};
  for (const [key, entry] of Object.entries(value)) {
    const normalized = normalizeMojibakePayload(entry);
    changed ||= normalized !== entry;
    next[key] = normalized;
  }

  return (changed ? next : value) as T;
}

function looksLikeMojibake(value: string): boolean {
  return SUSPICIOUS_FRAGMENTS.some(fragment => value.includes(fragment));
}

function isBetterDecodedValue(
  decoded: string,
  original: string,
  decodedScore: number,
  originalScore: number
): boolean {
  if (!decoded || decoded === original || REPLACEMENT_CHARACTER_PATTERN.test(decoded)) {
    return false;
  }

  if (INDIAN_SCRIPT_PATTERN.test(decoded)) {
    return true;
  }

  if (decodedScore < originalScore) {
    return true;
  }

  return decodedScore === 0 && EXTENDED_UNICODE_PATTERN.test(decoded) && !looksLikeMojibake(decoded);
}

function decodeUtf8FromLatin1(value: string): string | null {
  try {
    const bytes = Uint8Array.from(Array.from(value), character => character.charCodeAt(0) & 0xff);
    return new TextDecoder('utf-8', { fatal: false }).decode(bytes);
  } catch {
    return null;
  }
}

function mojibakeScore(value: string): number {
  return suspiciousFragmentCount(value) * 10 + replacementCharacterCount(value) * 25;
}

function suspiciousFragmentCount(value: string): number {
  return SUSPICIOUS_FRAGMENTS.reduce((count, fragment) => count + substringCount(value, fragment), 0);
}

function replacementCharacterCount(value: string): number {
  return (value.match(REPLACEMENT_CHARACTER_PATTERN) ?? []).length;
}

function substringCount(value: string, fragment: string): number {
  if (!fragment) {
    return 0;
  }

  let count = 0;
  let index = value.indexOf(fragment);
  while (index !== -1) {
    count += 1;
    index = value.indexOf(fragment, index + fragment.length);
  }

  return count;
}

function isPlainObject(value: unknown): value is Record<string, unknown> {
  if (!value || typeof value !== 'object') {
    return false;
  }

  const prototype = Object.getPrototypeOf(value);
  return prototype === Object.prototype || prototype === null;
}
