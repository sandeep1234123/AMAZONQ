import React from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { useProduct, useUpdateProduct } from '../hooks/useProducts';
import { UpdateProductDto } from '../types/product';
import ProductForm from '../components/ProductForm';
import { ArrowLeftIcon, ExclamationTriangleIcon } from '@heroicons/react/24/outline';

const EditProduct: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const productId = parseInt(id || '0');
  
  const { data: response, isLoading, error } = useProduct(productId);
  const updateProduct = useUpdateProduct();

  const handleSubmit = (data: UpdateProductDto) => {
    updateProduct.mutate(
      { id: productId, product: data },
      {
        onSuccess: (response) => {
          if (response.success) {
            navigate(`/products/${productId}`);
          }
        },
      }
    );
  };

  if (isLoading) {
    return (
      <div className="flex items-center justify-center py-12">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-600"></div>
      </div>
    );
  }

  if (error || !response?.success || !response.data) {
    return (
      <div className="text-center py-12">
        <ExclamationTriangleIcon className="w-16 h-16 text-red-500 mx-auto mb-4" />
        <h3 className="text-lg font-medium text-gray-900 mb-2">Product not found</h3>
        <p className="text-gray-600 mb-6">The product you're looking for doesn't exist</p>
        <button
          onClick={() => navigate('/products')}
          className="btn-primary"
        >
          Back to Products
        </button>
      </div>
    );
  }

  return (
    <div className="max-w-2xl mx-auto space-y-6">
      {/* Header */}
      <div className="flex items-center space-x-4">
        <button
          onClick={() => navigate(-1)}
          className="p-2 text-gray-400 hover:text-gray-600 transition-colors duration-200"
        >
          <ArrowLeftIcon className="w-6 h-6" />
        </button>
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Edit Product</h1>
          <p className="text-gray-600">Update product information</p>
        </div>
      </div>

      {/* Form */}
      <div className="card">
        <ProductForm
          product={response.data}
          onSubmit={handleSubmit}
          isLoading={updateProduct.isPending}
          submitText="Update Product"
        />
      </div>
    </div>
  );
};

export default EditProduct;