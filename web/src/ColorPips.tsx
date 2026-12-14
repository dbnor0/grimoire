export function ColorPips({ colors }: { colors?: string[] }) {
  if (!colors?.length) return <span className="pip c-C" title="colorless" />;
  return <>{colors.map(c => <span key={c} className={`pip c-${c}`} title={c} />)}</>;
}
