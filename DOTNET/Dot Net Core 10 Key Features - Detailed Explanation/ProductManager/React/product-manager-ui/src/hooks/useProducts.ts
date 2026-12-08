import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { productApi } from '../services/api';
import { Product, CreateProductDto, UpdateProductDto, ProductQueryDto } from '../types/product';
import toast from 'react-hot-toast';

// Query keys
export const productKeys = {
  all: ['products'] as const,
  lists: () => [...productKeys.all, 'list'] as const,
  list: (query: ProductQueryDto) => [...productKeys.lists(), query] as const,
  details: () => [...productKeys.all, 'detail'] as const,
  detail: (id: number) => [...productKeys.details(), id] as const,
};

// Get all products with pagination
export const useProducts = (query: ProductQueryDto = {}) => {
  return useQuery({
    queryKey: productKeys.list(query),
    queryFn: () => productApi.getAll(query),
    staleTime: 5 * 60 * 1000, // 5 minutes
    gcTime: 10 * 60 * 1000, // 10 minutes
  });
};

// Get single product
export const useProduct = (id: number) => {
  return useQuery({
    queryKey: productKeys.detail(id),
    queryFn: () => productApi.getById(id),
    enabled: !!id,
    staleTime: 5 * 60 * 1000,
  });
};

// Create product mutation
export const useCreateProduct = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (product: CreateProductDto) => productApi.create(product),
    onSuccess: (data) => {
      if (data.success) {
        queryClient.invalidateQueries({ queryKey: productKeys.lists() });
        toast.success(data.message || 'Product created successfully!');
      } else {
        toast.error(data.message || 'Failed to create product');
      }
    },
    onError: (error: any) => {
      toast.error(error.response?.data?.message || 'Failed to create product');
    },
  });
};

// Update product mutation
export const useUpdateProduct = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, product }: { id: number; product: UpdateProductDto }) =>
      productApi.update(id, product),
    onSuccess: (data, variables) => {
      if (data.success) {
        queryClient.invalidateQueries({ queryKey: productKeys.lists() });
        queryClient.invalidateQueries({ queryKey: productKeys.detail(variables.id) });
        toast.success(data.message || 'Product updated successfully!');
      } else {
        toast.error(data.message || 'Failed to update product');
      }
    },
    onError: (error: any) => {
      toast.error(error.response?.data?.message || 'Failed to update product');
    },
  });
};

// Delete product mutation
export const useDeleteProduct = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: number) => productApi.delete(id),
    onSuccess: (data) => {
      if (data.success) {
        queryClient.invalidateQueries({ queryKey: productKeys.lists() });
        toast.success(data.message || 'Product deleted successfully!');
      } else {
        toast.error(data.message || 'Failed to delete product');
      }
    },
    onError: (error: any) => {
      toast.error(error.response?.data?.message || 'Failed to delete product');
    },
  });
};