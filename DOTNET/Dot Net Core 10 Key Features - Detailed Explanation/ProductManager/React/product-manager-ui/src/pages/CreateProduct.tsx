import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useCreateProduct } from '../hooks/useProducts';
import { CreateProductDto } from '../types/product';
import ProductForm from '../components/ProductForm';
import { ArrowLeftIcon } from '@heroicons/react/24/outline';

const CreateProduct: React.FC = () => {
  const navigate = useNavigate();
  const createProduct = useCreateProduct();

  const handleSubmit = (data: CreateProductDto) => {
    createProduct.mutate(data, {
      onSuccess: (response) => {
        if (response.success && response.data) {
          navigate(`/products/${response.data.id}`);
        }
      },
    });
  };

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
          <h1 className="text-2xl font-bold text-gray-900">Add New Product</h1>
          <p className="text-gray-600">Create a new product in your inventory</p>
        </div>
      </div>

      {/* Form */}
      <div className="card">
        <ProductForm
          onSubmit={handleSubmit}
          isLoading={createProduct.isPending}
          submitText="Create Product"
        />
      </div>
    </div>
  );
};

export default CreateProduct;