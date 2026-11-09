import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { feesApi } from '../api/feesApi';
import { loansApi } from '../api/loansApi';
import type { FeeParams } from '../types/circulation';
import type { LoanParams } from '../types/loans';

export const useLoanList = (params: LoanParams) =>
  useQuery({
    queryKey: ['loans', 'list', params],
    queryFn: () => loansApi.list(params),
    placeholderData: keepPreviousData,
  });

export const useFeeList = (params: FeeParams) =>
  useQuery({
    queryKey: ['fees', 'list', params],
    queryFn: () => feesApi.list(params),
    placeholderData: keepPreviousData,
  });
