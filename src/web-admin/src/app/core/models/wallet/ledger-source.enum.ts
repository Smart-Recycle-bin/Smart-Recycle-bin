export const LedgerSource = {
  SessionAward: 'session_award',
  VoucherRedemption: 'voucher_redemption',
  ManualAdjustment: 'manual_adjustment',
} as const;

export type LedgerSource = (typeof LedgerSource)[keyof typeof LedgerSource];

export const LEDGER_SOURCE_LABELS: Record<LedgerSource, string> = {
  [LedgerSource.SessionAward]: 'Disposal credit',
  [LedgerSource.VoucherRedemption]: 'Redemption debit',
  [LedgerSource.ManualAdjustment]: 'Manual adjustment',
};
