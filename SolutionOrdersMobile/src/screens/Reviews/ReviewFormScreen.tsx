import { zodResolver } from '@hookform/resolvers/zod';
import React, { useEffect } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { ScrollView, StyleSheet, Text, TextInput, TouchableOpacity, View } from 'react-native';
import { z } from 'zod';
import Toast from 'react-native-toast-message';
import { useReview, useCreateReview, useUpdateReview } from '../../api/hooks/useReviews';
import { LoadingView } from '../../components/LoadingView';
import { StarRating } from '../../components/StarRating';
import { getApiErrorMessage } from '../../api/errors';

const schema = z.object({
  rating: z.number().min(1).max(5),
  comment: z.string().optional(),
});
type FormData = z.infer<typeof schema>;

interface Props {
  productId: number;
  reviewId?: number;
  onClose: () => void;
}

export function ReviewFormScreen({ productId, reviewId, onClose }: Props) {
  const isEdit = !!reviewId;
  const { data, isLoading } = useReview(reviewId ?? 0);
  const create = useCreateReview();
  const update = useUpdateReview();

  const { control, handleSubmit, reset, watch, setValue } = useForm<FormData>({
    resolver: zodResolver(schema),
    defaultValues: { rating: 5, comment: '' },
  });

  const rating = watch('rating');

  useEffect(() => {
    if (data) reset({ rating: data.rating, comment: data.comment ?? '' });
  }, [data, reset]);

  if (isEdit && isLoading) return <LoadingView />;

  const onSubmit = (values: FormData) => {
    if (isEdit) {
      update.mutate({ id: reviewId!, dto: { rating: values.rating, comment: values.comment || undefined } }, {
        onSuccess: () => { Toast.show({ type: 'success', text1: 'Review updated' }); onClose(); },
        onError: () => Toast.show({ type: 'error', text1: 'Update failed' }),
      });
    } else {
      create.mutate({ rating: values.rating, comment: values.comment || undefined, productId }, {
        onSuccess: () => { Toast.show({ type: 'success', text1: 'Review added' }); onClose(); },
        onError: (error) => Toast.show({ type: 'error', text1: 'Create failed', text2: getApiErrorMessage(error) }),
      });
    }
  };

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.content}>
      <View style={styles.header}>
        <Text style={styles.title}>{isEdit ? 'Edit Review' : 'Add Review'}</Text>
        <TouchableOpacity onPress={onClose}>
          <Text style={styles.cancel}>Cancel</Text>
        </TouchableOpacity>
      </View>

      <Text style={styles.label}>Rating *</Text>
      <StarRating value={rating} onChange={v => setValue('rating', v)} />

      <Text style={styles.label}>Comment</Text>
      <Controller control={control} name="comment" render={({ field: { value, onChange, onBlur } }) => (
        <TextInput style={[styles.input, styles.multiline]} value={value} onChangeText={onChange} onBlur={onBlur} placeholder="Write your review..." multiline numberOfLines={4} />
      )} />

      <TouchableOpacity style={styles.submit} onPress={handleSubmit(onSubmit)} disabled={create.isPending || update.isPending}>
        <Text style={styles.submitText}>{isEdit ? 'Save Review' : 'Submit Review'}</Text>
      </TouchableOpacity>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: '#fff' },
  content: { padding: 16 },
  header: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 },
  title: { fontSize: 20, fontWeight: '700' },
  cancel: { color: '#FF3B30', fontWeight: '600', fontSize: 16 },
  label: { fontSize: 14, fontWeight: '600', color: '#333', marginBottom: 8, marginTop: 16 },
  input: { backgroundColor: '#f5f5f5', borderWidth: 1, borderColor: '#ddd', borderRadius: 8, padding: 12, fontSize: 16 },
  multiline: { height: 100, textAlignVertical: 'top' },
  submit: { backgroundColor: '#007AFF', padding: 14, borderRadius: 8, alignItems: 'center', marginTop: 24 },
  submitText: { color: '#fff', fontWeight: '700', fontSize: 16 },
});
