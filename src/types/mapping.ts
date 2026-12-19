export interface RawBone {
  name: string;
  parent: string | null;
  head: [number, number, number];
  tail: [number, number, number];
}

export interface RawSkeletonSpec {
  source: string;
  armature_name: string;
  bone_count: number;
  bones: RawBone[];
  material_slots: string[];
}

export interface PrimaryPair {
  daz: string;
  inzoi: string;
  category: string;
  notes: string;
}

export interface WeightMergeRule {
  targetBone: string;
  category: string;
  reason: string;
}

export interface BoneMappingProfile {
  skeletonKey: string;
  displayName: string;
  sourceSkeleton: string;
  targetSkeleton: string;
  sourceBoneCount: number;
  targetBoneCount: number;
  coordinateSystem: {
    daz: {
      upAxis: string;
      forwardAxis: string;
      leftAxis: string;
      units: string;
      armatureName: string;
      rootBone: string;
      hipHeightCm?: number;
      pelvisHeightCm?: number;
      headHeightCm?: number;
    };
    inzoi: {
      upAxis: string;
      forwardAxis: string;
      leftAxis: string;
      units: string;
      armatureName: string;
      rootBone: string;
      pelvisHeightCm: number;
      headHeightCm: number;
    };
    toModKitAxisRotationDeg: { x: number; y: number; z: number };
    toDazAxisRotationDeg: { x: number; y: number; z: number };
    uniformHeightScaleToModKit: number;
    uniformHeightScaleToDaz: number;
    pelvisHeightScaleToModKit?: number;
    pelvisHeightScaleToDaz?: number;
  };
  referencePoseDelta: {
    dazPose: string;
    inzoiPose: string;
    upperArmDownFromHorizontalDeg: { daz: number; inzoi: number; deltaToModKit: number };
    elbowForwardBendDeg: { daz: number; inzoi: number; deltaToModKit: number };
    thighOutwardSplayDeg: { daz: number; inzoi: number; deltaToModKit: number };
  };
  animationRootMapping: {
    dazRootMotionBone: string;
    inzoiRootBone: string;
    inzoiPelvisBone: string;
    note: string;
  };
  primaryPairs: PrimaryPair[];
  toModKit: {
    directBoneMap: Record<string, string>;
    weightMergeRules: Record<string, WeightMergeRule>;
    optionalStripTwistToParent: Record<string, string>;
    optionalPreservePectoralMap?: Record<string, string>;
    preserveZeroWeightBonesInHierarchy: string[];
    maxBoneInfluencesPerVertex: number;
    unmappedPolicy: string;
  };
  toDaz: {
    directBoneMap: Record<string, string>;
    weightMergeRules: Record<string, WeightMergeRule>;
    nonDeformingUtilityBones: string[];
    utilityBoneFallback: Record<string, string>;
    unmappedPolicy: string;
  };
}

export interface TargetSkeletonProfile {
  targetKey: string;
  displayName: string;
  engine: string;
  upAxis: string;
  forwardAxis: string;
  unitScaleMeters: number;
  fbxGlobalScaleFromCm?: number;
  poseStandard: string;
  rootBone: string;
  maxBoneInfluencesPerVertex: number;
  textureStandard: string;
  ikHelperBones: string[];
  canonicalToTargetMap: Record<string, string>;
}

export interface BoneMappingData extends Omit<BoneMappingProfile, 'skeletonKey' | 'displayName'> {
  schemaVersion: string;
  profiles?: Record<string, BoneMappingProfile>;
  targetProfiles?: Record<string, TargetSkeletonProfile>;
}
