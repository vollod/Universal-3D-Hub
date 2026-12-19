import { useMemo, useState } from 'react';
import { Search } from 'lucide-react';
import type { PrimaryPair, TargetSkeletonProfile, WeightMergeRule } from '../types/mapping';

interface PrimaryTableProps {
  pairs: PrimaryPair[];
  selectedPair: PrimaryPair | null;
  onSelectPair: (pair: PrimaryPair) => void;
  sourceLabel?: string;
  targetProfile?: TargetSkeletonProfile | null;
}

export function PrimaryMappingTable({
  pairs,
  selectedPair,
  onSelectPair,
  sourceLabel = 'DAZ',
  targetProfile,
}: PrimaryTableProps) {
  const [query, setQuery] = useState('');
  const [category, setCategory] = useState('all');

  const resolveTargetBone = (canonicalInzoiBone: string) =>
    targetProfile?.canonicalToTargetMap?.[canonicalInzoiBone] ?? canonicalInzoiBone;

  const targetTitle = targetProfile ? `${targetProfile.engine} (${targetProfile.targetKey})` : 'InzoiBase (ModKit)';

  const categories = useMemo(() => {
    const set = new Set(pairs.map((p) => p.category));
    return ['all', ...Array.from(set)];
  }, [pairs]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return pairs.filter((p) => {
      if (category !== 'all' && p.category !== category) return false;
      if (!q) return true;
      const mappedTarget = resolveTargetBone(p.inzoi).toLowerCase();
      return (
        p.daz.toLowerCase().includes(q) ||
        p.inzoi.toLowerCase().includes(q) ||
        mappedTarget.includes(q) ||
        p.notes.toLowerCase().includes(q)
      );
    });
  }, [pairs, query, category, targetProfile]);

  return (
    <div className="bg-white border border-slate-200 rounded-lg overflow-hidden">
      <div className="flex flex-wrap items-center justify-between gap-4 px-5 py-3.5 border-b border-slate-200">
        <div>
          <h2 className="text-sm font-semibold text-slate-900">
            Прямое двустороннее соответствие 1:1 ({filtered.length} из {pairs.length})
          </h2>
          <p className="text-xs text-slate-500 mt-0.5">
            Целевой профиль: {targetTitle} · макс. {targetProfile?.maxBoneInfluencesPerVertex ?? 4} влияний на вершину
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <div className="relative">
            <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Поиск кости..."
              className="pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-200 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500 w-52"
            />
          </div>
          <select
            value={category}
            onChange={(e) => setCategory(e.target.value)}
            aria-label="Фильтр по категории"
            className="px-2.5 py-1.5 text-xs bg-white border border-slate-200 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500"
          >
            {categories.map((c) => (
              <option key={c} value={c}>
                {c === 'all' ? 'Все группы' : c}
              </option>
            ))}
          </select>
        </div>
      </div>

      {filtered.length === 0 ? (
        <div className="py-12 text-center text-xs text-slate-500">
          Совпадений не найдено. Попробуйте сбросить фильтр или изменить запрос.
        </div>
      ) : (
        <div className="overflow-x-auto max-h-[540px]">
          <table className="w-full text-left border-collapse text-xs">
            <thead className="bg-slate-50 text-slate-600 sticky top-0 border-b border-slate-200">
              <tr>
                <th className="py-2.5 px-4 font-semibold">#</th>
                <th className="py-2.5 px-4 font-semibold">{sourceLabel} (DAZ)</th>
                <th className="py-2.5 px-4 font-semibold">{targetTitle}</th>
                <th className="py-2.5 px-4 font-semibold">Группа</th>
                <th className="py-2.5 px-4 font-semibold">Примечание</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {filtered.map((p, idx) => {
                const isSelected = selectedPair?.daz === p.daz;
                const mappedTarget = resolveTargetBone(p.inzoi);
                return (
                  <tr
                    key={p.daz}
                    onClick={() => onSelectPair(p)}
                    className={`cursor-pointer transition-colors ${
                      isSelected ? 'bg-blue-50/70' : 'hover:bg-slate-50'
                    }`}
                  >
                    <td className="py-2 px-4 font-mono tabular-nums text-slate-400">{idx + 1}</td>
                    <td className="py-2 px-4 font-mono font-medium text-blue-700">{p.daz}</td>
                    <td className="py-2 px-4 font-mono font-medium text-amber-700">{mappedTarget}</td>
                    <td className="py-2 px-4 text-slate-600">{p.category}</td>
                    <td className="py-2 px-4 text-slate-500">{p.notes}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

interface MergeRulesTableProps {
  direction: 'ToModKit' | 'ToDaz';
  rules: Record<string, WeightMergeRule>;
  utilityBones?: string[];
  utilityFallback?: Record<string, string>;
  sourceLabel?: string;
  targetProfile?: TargetSkeletonProfile | null;
}

export function MergeRulesTable({
  direction,
  rules,
  utilityBones = [],
  utilityFallback = {},
  sourceLabel = 'DAZ',
  targetProfile,
}: MergeRulesTableProps) {
  const [query, setQuery] = useState('');
  const [category, setCategory] = useState('all');

  const resolveMergeTarget = (canonicalTarget: string) =>
    direction === 'ToModKit'
      ? (targetProfile?.canonicalToTargetMap?.[canonicalTarget] ?? canonicalTarget)
      : canonicalTarget;

  const targetEngineName = targetProfile?.targetKey ?? 'InzoiBase';

  const entries = useMemo(() => Object.entries(rules), [rules]);

  const categories = useMemo(() => {
    const set = new Set(entries.map(([, r]) => r.category));
    return ['all', ...Array.from(set)];
  }, [entries]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return entries.filter(([src, rule]) => {
      if (category !== 'all' && rule.category !== category) return false;
      if (!q) return true;
      const mapped = resolveMergeTarget(rule.targetBone).toLowerCase();
      return (
        src.toLowerCase().includes(q) ||
        rule.targetBone.toLowerCase().includes(q) ||
        mapped.includes(q) ||
        rule.reason.toLowerCase().includes(q)
      );
    });
  }, [entries, query, category, targetProfile, direction]);

  return (
    <div className="space-y-6">
      <div className="bg-white border border-slate-200 rounded-lg overflow-hidden">
        <div className="flex flex-wrap items-center justify-between gap-4 px-5 py-3.5 border-b border-slate-200">
          <div>
            <h2 className="text-sm font-semibold text-slate-900">
              {direction === 'ToModKit'
                ? `Правила слияния весов DAZ → ${targetEngineName} (${filtered.length} из ${entries.length})`
                : `Правила слияния весов InzoiBase → DAZ (${filtered.length} из ${entries.length})`}
            </h2>
            <p className="text-xs text-slate-500 mt-0.5">
              {direction === 'ToModKit'
                ? `Лишние кости ${sourceLabel} (hip, грудные/лицевые/стопа) переносятся на ближайшего родителя; макс. ${targetProfile?.maxBoneInfluencesPerVertex ?? 4} влияний.`
                : `Корректирующие, объемные (bulge/half/correctiveRoot) и доп. twist-кости InzoiBase сворачиваются в соответствующие кости ${sourceLabel}.`}
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-3">
            <div className="relative">
              <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                placeholder="Поиск кости..."
                className="pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-200 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500 w-52"
              />
            </div>
            <select
              value={category}
              onChange={(e) => setCategory(e.target.value)}
              aria-label="Фильтр по категории слияния"
              className="px-2.5 py-1.5 text-xs bg-white border border-slate-200 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500"
            >
              {categories.map((c) => (
                <option key={c} value={c}>
                  {c === 'all' ? 'Все группы' : c}
                </option>
              ))}
            </select>
          </div>
        </div>

        <div className="overflow-x-auto max-h-[520px]">
          <table className="w-full text-left border-collapse text-xs">
            <thead className="bg-slate-50 text-slate-600 sticky top-0 border-b border-slate-200">
              <tr>
                <th className="py-2.5 px-4 font-semibold">#</th>
                <th className="py-2.5 px-4 font-semibold">Исходная кость</th>
                <th className="py-2.5 px-4 font-semibold">Целевая кость (слияние весов)</th>
                <th className="py-2.5 px-4 font-semibold">Категория</th>
                <th className="py-2.5 px-4 font-semibold">Обоснование</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {filtered.map(([src, rule], idx) => (
                <tr key={src} className="hover:bg-slate-50">
                  <td className="py-2 px-4 font-mono tabular-nums text-slate-400">{idx + 1}</td>
                  <td className="py-2 px-4 font-mono font-medium text-slate-900">{src}</td>
                  <td className="py-2 px-4 font-mono font-medium text-blue-700">{resolveMergeTarget(rule.targetBone)}</td>
                  <td className="py-2 px-4 text-slate-600">{rule.category}</td>
                  <td className="py-2 px-4 text-slate-500">{rule.reason}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {direction === 'ToDaz' && utilityBones.length > 0 && (
        <div className="bg-white border border-slate-200 rounded-lg overflow-hidden">
          <div className="px-5 py-3.5 border-b border-slate-200">
            <h3 className="text-sm font-semibold text-slate-900">
              Нескининговые IK / Interaction-кости InzoiBase ({utilityBones.length})
            </h3>
            <p className="text-xs text-slate-500 mt-0.5">
              Удаляются при конвертации в DAZ; при наличии случайных весов используется указанный fallback.
            </p>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead className="bg-slate-50 text-slate-600 border-b border-slate-200">
                <tr>
                  <th className="py-2 px-4 font-semibold">IK / Interaction кость</th>
                  <th className="py-2 px-4 font-semibold">Fallback-кость в DAZ (если есть веса)</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {utilityBones.map((u) => (
                  <tr key={u} className="hover:bg-slate-50">
                    <td className="py-2 px-4 font-mono text-slate-800">{u}</td>
                    <td className="py-2 px-4 font-mono text-blue-700">{utilityFallback[u] ?? 'hip'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
