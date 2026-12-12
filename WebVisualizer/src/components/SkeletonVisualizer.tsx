import { useMemo, useState } from 'react';
import type { BoneMappingData, PrimaryPair, RawBone, RawSkeletonSpec, TargetSkeletonProfile } from '../types/mapping';

interface SkeletonVisualizerProps {
  dazSpec: RawSkeletonSpec;
  inzoiSpec: RawSkeletonSpec;
  mapping: BoneMappingData;
  selectedPair: PrimaryPair | null;
  onSelectPair: (pair: PrimaryPair | null) => void;
  targetProfile?: TargetSkeletonProfile | null;
}

type ViewPlane = 'front' | 'side';
type LayerMode = 'overlay' | 'daz' | 'inzoi';

function dazToZUp(pt: [number, number, number]): [number, number, number] {
  // Rx(+90°): X_inz = X_daz, Y_inz = -Z_daz, Z_inz = +Y_daz
  return [pt[0], -pt[2], pt[1]];
}

export function SkeletonVisualizer({
  dazSpec,
  inzoiSpec,
  mapping,
  selectedPair,
  onSelectPair,
  targetProfile,
}: SkeletonVisualizerProps) {
  const [plane, setPlane] = useState<ViewPlane>('front');
  const [layer, setLayer] = useState<LayerMode>('overlay');
  const [showCorrective, setShowCorrective] = useState(false);

  const primaryDazSet = useMemo(
    () => new Set(mapping.primaryPairs.map((p) => p.daz)),
    [mapping]
  );
  const primaryInzSet = useMemo(
    () => new Set(mapping.primaryPairs.map((p) => p.inzoi)),
    [mapping]
  );

  const dazMap = useMemo(() => {
    const m = new Map<string, { bone: RawBone; zup: [number, number, number] }>();
    for (const b of dazSpec.bones) {
      m.set(b.name, { bone: b, zup: dazToZUp(b.head) });
    }
    return m;
  }, [dazSpec]);

  const inzMap = useMemo(() => {
    const m = new Map<string, RawBone>();
    for (const b of inzoiSpec.bones) {
      m.set(b.name, b);
    }
    return m;
  }, [inzoiSpec]);

  // Project Z-Up [x, y, z] onto SVG viewport (width 420, height 480)
  // Vertical axis: Z from -5 to 180 cm -> ySvg from 460 down to 20
  // Horizontal axis: Front = X (-80..+80), Side = -Y (-45..+45 so facing -Y points right!)
  const project = (pt: [number, number, number]): [number, number] => {
    const scale = 2.4;
    const zSvg = 460 - pt[2] * scale;
    const hVal = plane === 'front' ? pt[0] : -pt[1];
    const hSvg = 210 + hVal * scale;
    return [hSvg, zSvg];
  };

  const renderLinks = (
    bones: RawBone[],
    getPos: (name: string) => [number, number, number] | undefined,
    isPrimary: (name: string) => boolean,
    color: string,
    selectedName?: string
  ) => {
    return bones.map((b) => {
      if (!b.parent) return null;
      if (!showCorrective && !isPrimary(b.name)) return null;
      const p1 = getPos(b.parent);
      const p2 = getPos(b.name);
      if (!p1 || !p2) return null;
      const [x1, y1] = project(p1);
      const [x2, y2] = project(p2);
      const isSelected = selectedName === b.name || selectedName === b.parent;
      return (
        <line
          key={b.name}
          x1={x1}
          y1={y1}
          x2={x2}
          y2={y2}
          stroke={isSelected ? '#0F172A' : color}
          strokeWidth={isSelected ? 2.5 : isPrimary(b.name) ? 1.6 : 0.7}
          strokeOpacity={isPrimary(b.name) ? 0.85 : 0.35}
        />
      );
    });
  };

  const renderJoints = (
    pairs: PrimaryPair[],
    side: 'daz' | 'inzoi',
    color: string
  ) => {
    return pairs.map((pair) => {
      const name = side === 'daz' ? pair.daz : pair.inzoi;
      const pt = side === 'daz' ? dazMap.get(name)?.zup : inzMap.get(name)?.head;
      if (!pt) return null;
      const [cx, cy] = project(pt);
      const active = selectedPair?.daz === pair.daz;
      return (
        <circle
          key={`${side}-${name}`}
          cx={cx}
          cy={cy}
          r={active ? 5 : 2.8}
          fill={active ? '#0F172A' : color}
          stroke="#FFFFFF"
          strokeWidth={active ? 1.5 : 0.75}
          className="cursor-pointer transition-opacity"
          onClick={() => onSelectPair(pair)}
        >
          <title>{`${pair.daz} ↔ ${pair.inzoi}`}</title>
        </circle>
      );
    });
  };

  const activeDazCoord = selectedPair ? dazMap.get(selectedPair.daz) : null;
  const activeInzCoord = selectedPair ? inzMap.get(selectedPair.inzoi) : null;

  return (
    <div className="bg-white border border-slate-200 rounded-lg overflow-hidden">
      <div className="flex flex-wrap items-center justify-between gap-4 px-5 py-3.5 border-b border-slate-200">
        <div>
          <h2 className="text-sm font-semibold text-slate-900">
            Проекция скелетов в единой системе (Z-Up)
          </h2>
          <p className="text-xs text-slate-500 mt-0.5">
            DAZ {mapping.sourceSkeleton} переведен поворотом Rx(+90°) к системе координат InzoiBase · Кликните по суставу для сравнения
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <div className="flex items-center gap-1 p-1 bg-slate-100 rounded-md">
            <button
              type="button"
              onClick={() => setPlane('front')}
              className={`px-2.5 py-1 text-xs font-medium rounded transition-colors whitespace-nowrap shrink-0 ${
                plane === 'front'
                  ? 'bg-white text-slate-900 shadow-xs'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Спереди (XZ)
            </button>
            <button
              type="button"
              onClick={() => setPlane('side')}
              className={`px-2.5 py-1 text-xs font-medium rounded transition-colors whitespace-nowrap shrink-0 ${
                plane === 'side'
                  ? 'bg-white text-slate-900 shadow-xs'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Сбоку (YZ)
            </button>
          </div>

          <div className="flex items-center gap-1 p-1 bg-slate-100 rounded-md">
            <button
              type="button"
              onClick={() => setLayer('overlay')}
              className={`px-2.5 py-1 text-xs font-medium rounded transition-colors whitespace-nowrap shrink-0 ${
                layer === 'overlay'
                  ? 'bg-white text-slate-900 shadow-xs'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Наложение
            </button>
            <button
              type="button"
              onClick={() => setLayer('daz')}
              className={`px-2.5 py-1 text-xs font-medium rounded transition-colors whitespace-nowrap shrink-0 ${
                layer === 'daz'
                  ? 'bg-white text-slate-900 shadow-xs'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Только DAZ
            </button>
            <button
              type="button"
              onClick={() => setLayer('inzoi')}
              className={`px-2.5 py-1 text-xs font-medium rounded transition-colors whitespace-nowrap shrink-0 ${
                layer === 'inzoi'
                  ? 'bg-white text-slate-900 shadow-xs'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Только inZOI
            </button>
          </div>

          <label className="flex items-center gap-2 text-xs text-slate-600 cursor-pointer select-none whitespace-nowrap">
            <input
              type="checkbox"
              checked={showCorrective}
              onChange={(e) => setShowCorrective(e.target.checked)}
              className="rounded border-slate-300 text-blue-600 focus:ring-blue-500"
            />
            Лишние/корректирующие кости
          </label>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 divide-y lg:divide-y-0 lg:divide-x divide-slate-200">
        <div className="lg:col-span-7 bg-slate-50/60 flex items-center justify-center p-4">
          <svg
            viewBox="0 0 420 480"
            className="w-full max-w-[420px] h-[440px]"
            role="img"
            aria-label={`Сравнение скелетов ${mapping.sourceSkeleton} и InzoiBase`}
          >
            {/* Floor & height guides */}
            <line x1="20" y1="460" x2="400" y2="460" stroke="#CBD5E1" strokeWidth="1" />
            <line x1="210" y1="15" x2="210" y2="465" stroke="#E2E8F0" strokeDasharray="3 3" strokeWidth="1" />
            {[50, 100, 150].map((cm) => {
              const y = 460 - cm * 2.4;
              return (
                <g key={cm}>
                  <line x1="20" y1={y} x2="400" y2={y} stroke="#E2E8F0" strokeDasharray="2 4" strokeWidth="1" />
                  <text x="24" y={y - 4} fontSize="10" fill="#64748B" className="font-mono">
                    {cm} см
                  </text>
                </g>
              );
            })}
            <text x="24" y="454" fontSize="10" fill="#64748B" className="font-mono">
              0 см (root)
            </text>

            {(layer === 'overlay' || layer === 'daz') && (
              <g>
                {renderLinks(
                  dazSpec.bones,
                  (n) => dazMap.get(n)?.zup,
                  (n) => primaryDazSet.has(n),
                  '#2563EB',
                  selectedPair?.daz
                )}
                {renderJoints(mapping.primaryPairs, 'daz', '#2563EB')}
              </g>
            )}

            {(layer === 'overlay' || layer === 'inzoi') && (
              <g>
                {renderLinks(
                  inzoiSpec.bones,
                  (n) => inzMap.get(n)?.head,
                  (n) => primaryInzSet.has(n),
                  '#D97706',
                  selectedPair?.inzoi
                )}
                {renderJoints(mapping.primaryPairs, 'inzoi', '#D97706')}
              </g>
            )}
          </svg>
        </div>

        <div className="lg:col-span-5 p-5 flex flex-col justify-between gap-5">
          <div className="space-y-4">
            <div className="flex items-center gap-6 text-xs text-slate-600">
              <span className="flex items-center gap-2">
                <span className="inline-block w-3 h-0.5 bg-blue-600" />
                {mapping.sourceSkeleton} (после Rx +90°)
              </span>
              <span className="flex items-center gap-2">
                <span className="inline-block w-3 h-0.5 bg-amber-600" />
                InzoiBase (эталон Z-Up)
              </span>
            </div>

            <div>
              <h3 className="text-xs font-semibold text-slate-900 mb-2">
                Расхождение исходной позы ({mapping.referencePoseDelta.dazPose} → {mapping.referencePoseDelta.inzoiPose})
              </h3>
              <dl className="divide-y divide-slate-100 border border-slate-200 rounded-md text-xs">
                <div className="flex items-center justify-between px-3 py-2">
                  <dt className="text-slate-600">Угол опускания плеча</dt>
                  <dd className="font-mono tabular-nums text-slate-900">
                    {mapping.referencePoseDelta.upperArmDownFromHorizontalDeg.daz}° →{' '}
                    {mapping.referencePoseDelta.upperArmDownFromHorizontalDeg.inzoi}° (
                    {mapping.referencePoseDelta.upperArmDownFromHorizontalDeg.deltaToModKit}°)
                  </dd>
                </div>
                <div className="flex items-center justify-between px-3 py-2">
                  <dt className="text-slate-600">Сгиб локтя вперед</dt>
                  <dd className="font-mono tabular-nums font-semibold text-amber-700">
                    {mapping.referencePoseDelta.elbowForwardBendDeg.daz}° →{' '}
                    {mapping.referencePoseDelta.elbowForwardBendDeg.inzoi}° (+
                    {mapping.referencePoseDelta.elbowForwardBendDeg.deltaToModKit}°)
                  </dd>
                </div>
                <div className="flex items-center justify-between px-3 py-2">
                  <dt className="text-slate-600">Отведение бедра (A-стойка)</dt>
                  <dd className="font-mono tabular-nums text-slate-900">
                    {mapping.referencePoseDelta.thighOutwardSplayDeg.daz}° →{' '}
                    {mapping.referencePoseDelta.thighOutwardSplayDeg.inzoi}° (
                    {mapping.referencePoseDelta.thighOutwardSplayDeg.deltaToModKit}°)
                  </dd>
                </div>
                <div className="flex items-center justify-between px-3 py-2">
                  <dt className="text-slate-600">Масштаб по высоте головы</dt>
                  <dd className="font-mono tabular-nums text-slate-900">
                    ×{mapping.coordinateSystem.uniformHeightScaleToModKit} (
                    {mapping.coordinateSystem.daz.headHeightCm ?? '—'} →{' '}
                    {mapping.coordinateSystem.inzoi.headHeightCm} см)
                  </dd>
                </div>
              </dl>
            </div>

            <div className="border border-slate-200 rounded-md p-3.5 bg-slate-50/50">
              <div className="text-xs font-semibold text-slate-900 mb-2">
                Выбранная пара костей
              </div>
              {selectedPair && activeDazCoord && activeInzCoord ? (
                <div className="space-y-2 text-xs">
                  <div className="flex items-center justify-between">
                    <span className="text-slate-500">DAZ (Y-Up исх.)</span>
                    <span className="font-mono font-medium text-blue-700">
                      {selectedPair.daz} · [{activeDazCoord.bone.head.map((v) => v.toFixed(2)).join(', ')}]
                    </span>
                  </div>
                  <div className="flex items-center justify-between">
                    <span className="text-slate-500">DAZ (после Rx +90°)</span>
                    <span className="font-mono text-slate-700 tabular-nums">
                      [{activeDazCoord.zup.map((v) => v.toFixed(2)).join(', ')}]
                    </span>
                  </div>
                  <div className="flex items-center justify-between">
                    <span className="text-slate-500">{targetProfile?.targetKey ?? 'InzoiBase'}</span>
                    <span className="font-mono font-medium text-amber-700 tabular-nums">
                      {targetProfile?.canonicalToTargetMap?.[selectedPair.inzoi] ?? selectedPair.inzoi} · [{activeInzCoord.head.map((v) => v.toFixed(2)).join(', ')}]
                    </span>
                  </div>
                  <p className="text-slate-600 pt-1 border-t border-slate-200">
                    {selectedPair.notes}
                  </p>
                </div>
              ) : (
                <p className="text-xs text-slate-500">
                  Нажмите на любой сустав на схеме слева или строку в таблице ниже, чтобы сравнить точные координаты.
                </p>
              )}
            </div>
          </div>

          <div className="text-xs text-slate-500 border-t border-slate-200 pt-3">
            Корень в анимации: DAZ{' '}
            <code className="font-mono text-slate-800">
              {mapping.animationRootMapping.dazRootMotionBone}
            </code>{' '}
            ↔ {targetProfile?.targetKey ?? 'InzoiBase'}{' '}
            <code className="font-mono text-slate-800">
              {targetProfile?.canonicalToTargetMap?.[mapping.animationRootMapping.inzoiPelvisBone] ?? mapping.animationRootMapping.inzoiPelvisBone}
            </code>{' '}
            (узел{' '}
            <code className="font-mono text-slate-800">
              {targetProfile?.rootBone ?? mapping.animationRootMapping.inzoiRootBone}
            </code>
            , ось {targetProfile?.upAxis ?? 'Z'}-Up, текстуры {targetProfile?.textureStandard ?? 'UE5_ORM_DirectX'}).
          </div>
        </div>
      </div>
    </div>
  );
}
