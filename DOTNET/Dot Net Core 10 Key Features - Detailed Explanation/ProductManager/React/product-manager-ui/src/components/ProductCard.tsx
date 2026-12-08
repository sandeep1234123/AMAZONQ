import React from 'react';
import { Link } from 'react-router-dom';
import { Product } from '../types/product';
import { PencilIcon, TrashIcon, EyeIcon } from '@heroicons/react/24/outline';
import { useDeleteProduct } from '../hooks/useProducts';

interface ProductCardProps {
  product: Product;
}

const ProductCard: React.FC<ProductCardProps> = ({ product }) => {
  const deleteProduct = useDeleteProduct();

  const handleDelete = () => {
    if (window.confirm('Are you sure you want to delete this product?')) {
      deleteProduct.mutate(product.id);
    }
  };

  const formatPrice = (price: number) => {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
    }).format(price);
  };

  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('en-US', {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
    });
  };

  return (
    <div className="card hover:shadow-xl transition-shadow duration-300">
      <div className="flex justify-between items-start mb-4">
        <div className="flex-1">
          <h3 className="text-lg font-semibold text-gray-900 mb-2">
            {product.name}
          </h3>
          <p className="text-gray-600 text-sm mb-3 line-clamp-2">
            {product.description || 'No description available'}
          </p>
        </div>
        <div className={`px-2 py-1 rounded-full text-xs font-medium ${
          product.isActive 
            ? 'bg-green-100 text-green-800' 
            : 'bg-red-100 text-red-800'
        }`}>
          {product.isActive ? 'Active' : 'Inactive'}
        </div>
      </div>

      <div className="space-y-2 mb-4">
        <div className="flex justify-between items-center">
          <span className="text-sm text-gray-500">Price:</span>
          <span className="text-lg font-bold text-blue-600">
            {formatPrice(product.price)}
          </span>
        </div>
        
        <div className="flex justify-between items-center">
          <span className="text-sm text-gray-500">Stock:</span>
          <span className={`font-medium ${
            product.stock > 10 ? 'text-green-600' : 
            product.stock > 0 ? 'text-yellow-600' : 'text-red-600'
          }`}>
            {product.stock} units
          </span>
        </div>

        {product.category && (
          <div className="flex justify-between items-center">
            <span className="text-sm text-gray-500">Category:</span>
            <span className="text-sm font-medium text-gray-700">
              {product.category}
            </span>
          </div>
        )}

        <div className="flex justify-between items-center">
          <span className="text-sm text-gray-500">Created:</span>
          <span className="text-sm text-gray-700">
            {formatDate(product.createdAt)}
          </span>
        </div>
      </div>

      <div className="flex space-x-2 pt-4 border-t border-gray-200">
        <Link
          to={`/products/${product.id}`}
          className="flex-1 flex items-center justify-center px-3 py-2 text-sm font-medium text-blue-600 bg-blue-50 rounded-lg hover:bg-blue-100 transition-colors duration-200"
        >
          <EyeIcon className="w-4 h-4 mr-1" />
          View
        </Link>
        
        <Link
          to={`/products/${product.id}/edit`}
          className="flex-1 flex items-center justify-center px-3 py-2 text-sm font-medium text-green-600 bg-green-50 rounded-lg hover:bg-green-100 transition-colors duration-200"
        >
          <PencilIcon className="w-4 h-4 mr-1" />
          Edit
        </Link>
        
        <button
          onClick={handleDelete}
          disabled={deleteProduct.isPending}
          className="flex-1 flex items-center justify-center px-3 py-2 text-sm font-medium text-red-600 bg-red-50 rounded-lg hover:bg-red-100 transition-colors duration-200 disabled:opacity-50"
        >
          <TrashIcon className="w-4 h-4 mr-1" />
          {deleteProduct.isPending ? 'Deleting...' : 'Delete'}
        </button>
      </div>
    </div>
  );
};

export default ProductCard;