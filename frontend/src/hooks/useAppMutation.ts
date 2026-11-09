import { useMutation, useQueryClient, type QueryKey } from '@tanstack/react-query';
import { App } from 'antd';
import { errorText } from '../utils/errors';

interface AppMutationOptions<TData, TVariables> {
  mutationFn: (variables: TVariables) => Promise<TData>;
  /** Các khóa query cần làm mới khi thành công. */
  invalidate?: QueryKey[];
  /** Thông báo thành công; trả undefined để không hiện. */
  success?: string | ((data: TData, variables: TVariables) => string | undefined);
  onSuccess?: (data: TData, variables: TVariables) => void;
  /** Thay cho toast lỗi mặc định (vd: gán lỗi vào form). */
  onError?: (error: unknown, variables: TVariables) => void;
}

/** useMutation theo quy ước dự án: thành công → invalidate + message.success; lỗi → message.error. */
export function useAppMutation<TData = unknown, TVariables = void>(options: AppMutationOptions<TData, TVariables>) {
  const queryClient = useQueryClient();
  const { message } = App.useApp();

  return useMutation<TData, unknown, TVariables>({
    mutationFn: options.mutationFn,
    onSuccess: (data, variables) => {
      options.invalidate?.forEach((queryKey) => void queryClient.invalidateQueries({ queryKey }));
      const text = typeof options.success === 'function' ? options.success(data, variables) : options.success;
      if (text) void message.success(text);
      options.onSuccess?.(data, variables);
    },
    onError: (error, variables) => {
      if (options.onError) options.onError(error, variables);
      else void message.error(errorText(error));
    },
  });
}
