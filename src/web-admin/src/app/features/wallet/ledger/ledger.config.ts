import { TableColumn } from '@shared/components/table/data-table/data-table';
import { LedgerRow } from '@models/wallet/ledger.view-model';
import { LedgerSource, LEDGER_SOURCE_LABELS } from '@models/wallet/ledger-source.enum';
import { LedgerEntryType } from '@models/wallet/ledger-entry-type.enum';
import { BadgeVariant } from '@shared/components/badge/badge';
import { SelectOption } from '@shared/components/form/select/select';
import { SegmentedOption } from '@shared/components/segmented-control/segmented-control';
import { NumberCellTone } from '@shared/components/table/cells/number-cell/number-cell';

export const LEDGER_TABLE_COLUMNS: TableColumn<LedgerRow>[] = [
  {
    key: 'transactionId',
    label: 'Transaction ID',
    width: '10%',
  },
  {
    key: 'timestamp',
    label: 'Timestamp',
    sortable: true,
    value: (row) => (row.timestamp ? new Date(row.timestamp).getTime() : 0),
    width: '12.5%',
  },
  {
    key: 'userName',
    label: 'User',
    sortable: true,
    width: '16.5%',
  },
  {
    key: 'binId',
    label: 'Bin',
    width: '7%',
  },
  {
    key: 'detailText',
    label: 'Items / Detail',
    width: '20%',
  },
  {
    key: 'pointsDelta',
    label: 'Points Delta',
    align: 'right',
    sortable: true,
    width: '9.5%',
  },
  {
    key: 'runningBalance',
    label: 'Balance',
    align: 'right',
    sortable: true,
    width: '8.5%',
  },
  {
    key: 'source',
    label: 'Type',
    sortable: true,
    width: '16%',
  },
];

export const LEDGER_SORT_OPTIONS: SelectOption[] = [
  { label: 'Default order', value: '' },
  ...LEDGER_TABLE_COLUMNS.filter((col) => col.sortable).map((col) => ({
    label: col.label,
    value: col.key,
  })),
];

export const LEDGER_TYPE_OPTIONS: SelectOption[] = [
  { label: 'All sources', value: '' },
  { label: LEDGER_SOURCE_LABELS[LedgerSource.SessionAward], value: LedgerSource.SessionAward },
  { label: LEDGER_SOURCE_LABELS[LedgerSource.VoucherRedemption], value: LedgerSource.VoucherRedemption },
  { label: LEDGER_SOURCE_LABELS[LedgerSource.ManualAdjustment], value: LedgerSource.ManualAdjustment },
];

export const LEDGER_ENTRY_TYPE_OPTIONS: SelectOption[] = [
  { label: 'All entry types', value: '' },
  { label: 'Credit (+)', value: LedgerEntryType.Credit },
  { label: 'Debit (-)', value: LedgerEntryType.Debit },
];

export const ADJUSTMENT_TYPE_OPTIONS: SegmentedOption<LedgerEntryType>[] = [
  { label: 'Credit (+)', value: LedgerEntryType.Credit },
  { label: 'Debit (-)', value: LedgerEntryType.Debit },
];

export function formatSignedPoints(points: number): string {
  if (points > 0) {
    return `+${points.toLocaleString('en-US')}`;
  }
  return points.toLocaleString('en-US');
}

export function getPointsTone(points: number): NumberCellTone {
  if (points > 0) return 'positive';
  if (points < 0) return 'negative';
  return 'default';
}

export function getLedgerSourceBadgeVariant(source: unknown): BadgeVariant {
  switch (source) {
    case LedgerSource.SessionAward:
      return 'success';
    case LedgerSource.VoucherRedemption:
      return 'neutral';
    case LedgerSource.ManualAdjustment:
      return 'warning';
    default:
      return 'neutral';
  }
}

export function getLedgerSourceLabel(source: unknown): string {
  if (source === 'session_confirm') {
    return LEDGER_SOURCE_LABELS[LedgerSource.SessionAward];
  }
  if (source === 'reward_redemption') {
    return LEDGER_SOURCE_LABELS[LedgerSource.VoucherRedemption];
  }
  if (typeof source === 'string' && Object.prototype.hasOwnProperty.call(LEDGER_SOURCE_LABELS, source)) {
    return LEDGER_SOURCE_LABELS[source as LedgerSource];
  }
  return String(source ?? '');
}
