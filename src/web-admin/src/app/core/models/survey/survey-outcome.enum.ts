export const SurveyOutcome = {
  Confirmed: 'confirmed',
  CorrectionSubmitted: 'correction_submitted',
} as const;

export type SurveyOutcome = (typeof SurveyOutcome)[keyof typeof SurveyOutcome];

export const SURVEY_OUTCOME_LABELS: Record<SurveyOutcome, string> = {
  [SurveyOutcome.Confirmed]: 'Confirmed',
  [SurveyOutcome.CorrectionSubmitted]: 'Correction submitted',
};
