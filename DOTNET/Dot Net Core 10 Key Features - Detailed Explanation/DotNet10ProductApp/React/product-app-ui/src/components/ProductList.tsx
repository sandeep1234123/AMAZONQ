import React, { useState, useEffect } from 'react';
import { productApi } from '../services/api';
import type { Product, CreateProductDto, UpdateProductDto } from '../services/api';

interface ProductListProps {
  isAdmin: boolean;
}

const ProductList: React.FC<ProductListProps> = ({ isAdmin }) => {
  const [products, setProducts] = useState<Product[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [newProduct, setNewProduct] = useState<CreateProductDto>({ name: '', description: '', price: 0, imageUrl: '', imageBase64: '' });
  const [editingProduct, setEditingProduct] = useState<Product | null>(null);
  const [viewingProduct, setViewingProduct] = useState<Product | null>(null);
  const [currentView, setCurrentView] = useState<'list' | 'add' | 'edit' | 'view'>('list');

  useEffect(() => {
    loadProducts();
  }, []);

  const loadProducts = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await productApi.getAll();
      setProducts(data);
    } catch (err: any) {
      setError(err.response?.data?.message || 'Failed to load products');
    } finally {
      setLoading(false);
    }
  };

  const handleAdd = async () => {
    if (!newProduct.name || !newProduct.description || newProduct.price <= 0) {
      alert('Please fill all fields with valid data');
      return;
    }

    try {
      console.log('Creating product with data:', newProduct);
      const result = await productApi.create(newProduct);
      console.log('Product created:', result);
      setNewProduct({ name: '', description: '', price: 0, imageUrl: '', imageBase64: '' });
      setCurrentView('list');
      loadProducts();
    } catch (err: any) {
      console.error('Error creating product:', err);
      alert(err.response?.data?.message || 'Error adding product');
    }
  };

  const handleDelete = async (id: number) => {
    if (window.confirm('Delete this product?')) {
      try {
        await productApi.delete(id);
        loadProducts();
      } catch (err: any) {
        alert(err.response?.data?.message || 'Error deleting product');
      }
    }
  };

  const handleEdit = (product: Product) => {
    setEditingProduct({...product});
    setCurrentView('edit');
  };

  const handleView = (product: Product) => {
    setViewingProduct(product);
    setCurrentView('view');
  };

  const handleUpdate = async () => {
    if (!editingProduct || !editingProduct.name || !editingProduct.description || editingProduct.price <= 0) {
      alert('Please fill all fields with valid data');
      return;
    }

    try {
      const updateDto: UpdateProductDto = {
        name: editingProduct.name,
        description: editingProduct.description,
        price: editingProduct.price,
        imageUrl: editingProduct.imageUrl,
        imageBase64: editingProduct.imageBase64
      };
      console.log('Updating product with data:', updateDto);
      const result = await productApi.update(editingProduct.id, updateDto);
      console.log('Product updated:', result);
      setEditingProduct(null);
      setCurrentView('list');
      loadProducts();
    } catch (err: any) {
      console.error('Error updating product:', err);
      alert(err.response?.data?.message || 'Error updating product');
    }
  };

  const getBreadcrumbs = () => {
    const breadcrumbs: Array<{ label: string; onClick: (() => void) | null }> = [{ label: 'Home', onClick: () => setCurrentView('list') }];
    
    switch (currentView) {
      case 'add':
        breadcrumbs.push({ label: 'Products', onClick: () => setCurrentView('list') });
        breadcrumbs.push({ label: 'Add Product', onClick: null });
        break;
      case 'edit':
        breadcrumbs.push({ label: 'Products', onClick: () => setCurrentView('list') });
        breadcrumbs.push({ label: `Edit: ${editingProduct?.name}`, onClick: null });
        break;
      case 'view':
        breadcrumbs.push({ label: 'Products', onClick: () => setCurrentView('list') });
        breadcrumbs.push({ label: `View: ${viewingProduct?.name}`, onClick: null });
        break;
      default:
        breadcrumbs.push({ label: 'Products', onClick: null });
    }
    
    return breadcrumbs;
  };

  const renderBreadcrumbs = () => (
    <div style={{ 
      padding: '15px 0', 
      borderBottom: '1px solid #e1e5e9',
      marginBottom: '20px'
    }}>
      {getBreadcrumbs().map((crumb, index) => (
        <span key={index}>
          {crumb.onClick ? (
            <button 
              onClick={crumb.onClick}
              style={{
                background: 'none',
                border: 'none',
                color: '#007bff',
                cursor: 'pointer',
                textDecoration: 'underline',
                fontSize: '14px'
              }}
            >
              {crumb.label}
            </button>
          ) : (
            <span style={{ color: '#6c757d', fontSize: '14px' }}>{crumb.label}</span>
          )}
          {index < getBreadcrumbs().length - 1 && <span style={{ margin: '0 8px', color: '#6c757d' }}>/</span>}
        </span>
      ))}
    </div>
  );

  if (loading) return (
    <div style={{ textAlign: 'center', padding: '50px', fontSize: '18px' }}>
      🔄 Loading products from database...
    </div>
  );

  if (error) return (
    <div style={{ textAlign: 'center', padding: '50px', color: '#dc3545' }}>
      ❌ {error}
      <br />
      <button onClick={loadProducts} style={{ marginTop: '10px', padding: '10px 20px', backgroundColor: '#007bff', color: 'white', border: 'none', borderRadius: '5px', cursor: 'pointer' }}>
        Retry
      </button>
    </div>
  );

  return (
    <div style={{ 
      maxWidth: '1200px', 
      margin: '0 auto', 
      padding: window.innerWidth < 768 ? '10px' : '20px', 
      backgroundColor: '#f8f9fa', 
      minHeight: '100vh' 
    }}>
      {renderBreadcrumbs()}
      
      {currentView === 'list' && (
        <>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '30px' }}>
            <h1 style={{ color: '#333', margin: 0 }}>🛍️ Products from Database ({products.length})</h1>
            {isAdmin && (
              <button 
                onClick={() => setCurrentView('add')}
                style={{ 
                  padding: '12px 24px', 
                  backgroundColor: '#28a745', 
                  color: 'white', 
                  border: 'none', 
                  borderRadius: '5px',
                  cursor: 'pointer',
                  fontSize: '16px'
                }}
              >
                ➕ Add Product
              </button>
            )}
          </div>
          
          <div style={{ 
            display: 'grid', 
            gridTemplateColumns: window.innerWidth < 768 ? '1fr' : 'repeat(auto-fill, minmax(300px, 1fr))', 
            gap: window.innerWidth < 768 ? '15px' : '20px'
          }}>
            {products.map((product) => (
              <div 
                key={product.id} 
                style={{ 
                  backgroundColor: 'white',
                  borderRadius: '10px',
                  overflow: 'hidden',
                  boxShadow: '0 2px 10px rgba(0,0,0,0.1)',
                  transition: 'transform 0.2s'
                }}
              >
                {(product.imageUrl || product.imageBase64) ? (
                  <img 
                    src={product.imageBase64 || product.imageUrl}
                    alt={product.name}
                    style={{ 
                      width: '100%', 
                      height: window.innerWidth < 768 ? '200px' : '220px',
                      objectFit: 'fill',
                      borderRadius: '10px 10px 0 0'
                    }}
                    onError={(e) => {
                      const target = e.target as HTMLImageElement;
                      target.style.display = 'none';
                      const nextElement = target.nextElementSibling as HTMLElement;
                      if (nextElement) nextElement.style.display = 'flex';
                    }}
                  />
                ) : null}
                <div style={{ 
                  width: '100%', 
                  height: window.innerWidth < 768 ? '200px' : '220px',
                  backgroundColor: '#f8f9fa',
                  display: (product.imageUrl || product.imageBase64) ? 'none' : 'flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  fontSize: window.innerWidth < 768 ? '40px' : '48px',
                  color: '#6c757d',
                  border: '2px dashed #dee2e6',
                  borderRadius: '10px 10px 0 0'
                }}>
                  📦
                </div>
                <div style={{ padding: '20px' }}>
                  <h3 style={{ margin: '0 0 10px 0', color: '#333' }}>{product.name}</h3>
                  <p style={{ margin: '0 0 10px 0', color: '#666', fontSize: '14px', lineHeight: '1.4' }}>
                    {product.description.length > 100 ? `${product.description.substring(0, 100)}...` : product.description}
                  </p>
                  <p style={{ fontSize: '18px', color: '#28a745', fontWeight: 'bold', margin: '0 0 15px 0' }}>
                    ${product.price.toFixed(2)}
                  </p>
                  <p style={{ fontSize: '12px', color: '#666', margin: '0 0 15px 0' }}>
                    Added: {new Date(product.createdAt).toLocaleDateString()}
                  </p>
                  <div style={{ display: 'flex', gap: '8px' }}>
                    <button 
                      onClick={() => handleView(product)}
                      style={{ 
                        flex: isAdmin ? 1 : '100%', padding: '8px', backgroundColor: '#17a2b8', color: 'white', 
                        border: 'none', borderRadius: '4px', cursor: 'pointer', fontSize: '12px'
                      }}
                    >
                      👁️ View
                    </button>
                    {isAdmin && (
                      <>
                        <button 
                          onClick={() => handleEdit(product)}
                          style={{ 
                            flex: 1, padding: '8px', backgroundColor: '#007bff', color: 'white', 
                            border: 'none', borderRadius: '4px', cursor: 'pointer', fontSize: '12px'
                          }}
                        >
                          ✏️ Edit
                        </button>
                        <button 
                          onClick={() => handleDelete(product.id)}
                          style={{ 
                            flex: 1, padding: '8px', backgroundColor: '#dc3545', color: 'white', 
                            border: 'none', borderRadius: '4px', cursor: 'pointer', fontSize: '12px'
                          }}
                        >
                          🗑️ Delete
                        </button>
                      </>
                    )}
                  </div>
                </div>
              </div>
            ))}
          </div>
        </>
      )}
      
      {currentView === 'add' && (
        <div style={{ backgroundColor: 'white', padding: '30px', borderRadius: '10px', boxShadow: '0 2px 10px rgba(0,0,0,0.1)' }}>
          <h2 style={{ marginBottom: '20px', color: '#333' }}>➕ Add New Product</h2>
          <div style={{ marginBottom: '20px' }}>
            <label style={{ display: 'block', marginBottom: '5px', fontWeight: '500' }}>Product Name</label>
            <input
              type="text"
              value={newProduct.name}
              onChange={(e) => setNewProduct({ ...newProduct, name: e.target.value })}
              style={{ width: '100%', padding: '12px', border: '1px solid #ddd', borderRadius: '5px', fontSize: '16px' }}
              placeholder="Enter product name"
            />
          </div>
          <div style={{ marginBottom: '20px' }}>
            <label style={{ display: 'block', marginBottom: '5px', fontWeight: '500' }}>Description</label>
            <textarea
              value={newProduct.description}
              onChange={(e) => setNewProduct({ ...newProduct, description: e.target.value })}
              style={{ width: '100%', padding: '12px', border: '1px solid #ddd', borderRadius: '5px', fontSize: '16px', minHeight: '100px' }}
              placeholder="Enter product description"
            />
          </div>
          <div style={{ marginBottom: '20px' }}>
            <label style={{ display: 'block', marginBottom: '5px', fontWeight: '500' }}>Price ($)</label>
            <input
              type="number"
              step="0.01"
              value={newProduct.price}
              onChange={(e) => setNewProduct({ ...newProduct, price: parseFloat(e.target.value) || 0 })}
              style={{ width: '100%', padding: '12px', border: '1px solid #ddd', borderRadius: '5px', fontSize: '16px' }}
              placeholder="0.00"
            />
          </div>
          <div style={{ marginBottom: '20px' }}>
            <label style={{ display: 'block', marginBottom: '5px', fontWeight: '500' }}>Product Image</label>
            <div style={{ marginBottom: '10px' }}>
              <input
                type="file"
                accept="image/*"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) {
                    const reader = new FileReader();
                    reader.onload = () => {
                      setNewProduct({ ...newProduct, imageBase64: reader.result as string, imageUrl: '' });
                    };
                    reader.readAsDataURL(file);
                  }
                }}
                style={{ width: '100%', padding: '8px', border: '1px solid #ddd', borderRadius: '5px' }}
              />
            </div>
            <div style={{ textAlign: 'center', margin: '10px 0', color: '#6c757d' }}>OR</div>
            <input
              type="url"
              value={newProduct.imageUrl || ''}
              onChange={(e) => setNewProduct({ ...newProduct, imageUrl: e.target.value, imageBase64: '' })}
              style={{ width: '100%', padding: '12px', border: '1px solid #ddd', borderRadius: '5px', fontSize: '16px' }}
              placeholder="Enter image URL"
            />
          </div>
          <div style={{ display: 'flex', gap: '10px' }}>
            <button onClick={handleAdd} style={{ padding: '12px 24px', backgroundColor: '#28a745', color: 'white', border: 'none', borderRadius: '5px', cursor: 'pointer' }}>
              💾 Save Product
            </button>
            <button onClick={() => setCurrentView('list')} style={{ padding: '12px 24px', backgroundColor: '#6c757d', color: 'white', border: 'none', borderRadius: '5px', cursor: 'pointer' }}>
              ❌ Cancel
            </button>
          </div>
        </div>
      )}
      
      {currentView === 'edit' && editingProduct && (
        <div style={{ backgroundColor: 'white', padding: '30px', borderRadius: '10px', boxShadow: '0 2px 10px rgba(0,0,0,0.1)' }}>
          <h2 style={{ marginBottom: '20px', color: '#333' }}>✏️ Edit Product</h2>
          <div style={{ marginBottom: '20px' }}>
            <label style={{ display: 'block', marginBottom: '5px', fontWeight: '500' }}>Product Name</label>
            <input
              type="text"
              value={editingProduct.name}
              onChange={(e) => setEditingProduct({ ...editingProduct, name: e.target.value })}
              style={{ width: '100%', padding: '12px', border: '1px solid #ddd', borderRadius: '5px', fontSize: '16px' }}
            />
          </div>
          <div style={{ marginBottom: '20px' }}>
            <label style={{ display: 'block', marginBottom: '5px', fontWeight: '500' }}>Description</label>
            <textarea
              value={editingProduct.description}
              onChange={(e) => setEditingProduct({ ...editingProduct, description: e.target.value })}
              style={{ width: '100%', padding: '12px', border: '1px solid #ddd', borderRadius: '5px', fontSize: '16px', minHeight: '100px' }}
            />
          </div>
          <div style={{ marginBottom: '20px' }}>
            <label style={{ display: 'block', marginBottom: '5px', fontWeight: '500' }}>Price ($)</label>
            <input
              type="number"
              step="0.01"
              value={editingProduct.price}
              onChange={(e) => setEditingProduct({ ...editingProduct, price: parseFloat(e.target.value) || 0 })}
              style={{ width: '100%', padding: '12px', border: '1px solid #ddd', borderRadius: '5px', fontSize: '16px' }}
            />
          </div>
          <div style={{ marginBottom: '20px' }}>
            <label style={{ display: 'block', marginBottom: '5px', fontWeight: '500' }}>Product Image</label>
            <div style={{ marginBottom: '10px' }}>
              <input
                type="file"
                accept="image/*"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) {
                    const reader = new FileReader();
                    reader.onload = () => {
                      setEditingProduct({ ...editingProduct, imageBase64: reader.result as string, imageUrl: '' });
                    };
                    reader.readAsDataURL(file);
                  }
                }}
                style={{ width: '100%', padding: '8px', border: '1px solid #ddd', borderRadius: '5px' }}
              />
            </div>
            <div style={{ textAlign: 'center', margin: '10px 0', color: '#6c757d' }}>OR</div>
            <input
              type="url"
              value={editingProduct.imageUrl || ''}
              onChange={(e) => setEditingProduct({ ...editingProduct, imageUrl: e.target.value, imageBase64: '' })}
              style={{ width: '100%', padding: '12px', border: '1px solid #ddd', borderRadius: '5px', fontSize: '16px' }}
              placeholder="Enter image URL"
            />
          </div>
          <div style={{ display: 'flex', gap: '10px' }}>
            <button onClick={handleUpdate} style={{ padding: '12px 24px', backgroundColor: '#28a745', color: 'white', border: 'none', borderRadius: '5px', cursor: 'pointer' }}>
              💾 Update Product
            </button>
            <button onClick={() => setCurrentView('list')} style={{ padding: '12px 24px', backgroundColor: '#6c757d', color: 'white', border: 'none', borderRadius: '5px', cursor: 'pointer' }}>
              ❌ Cancel
            </button>
          </div>
        </div>
      )}
      
      {currentView === 'view' && viewingProduct && (
        <div style={{ backgroundColor: 'white', padding: '30px', borderRadius: '10px', boxShadow: '0 2px 10px rgba(0,0,0,0.1)' }}>
          <h2 style={{ marginBottom: '20px', color: '#333' }}>👁️ Product Details</h2>
          <div style={{ display: 'flex', gap: '30px', flexWrap: 'wrap', alignItems: 'flex-start' }}>
            {(viewingProduct.imageUrl || viewingProduct.imageBase64) ? (
              <img 
                src={viewingProduct.imageBase64 || viewingProduct.imageUrl}
                alt={viewingProduct.name}
                style={{ 
                  width: '100%', 
                  maxWidth: window.innerWidth < 768 ? '100%' : '400px',
                  height: window.innerWidth < 768 ? '250px' : '300px',
                  objectFit: 'fill',
                  borderRadius: '10px' 
                }}
                onError={(e) => {
                  const target = e.target as HTMLImageElement;
                  target.style.display = 'none';
                  const nextElement = target.nextElementSibling as HTMLElement;
                  if (nextElement) nextElement.style.display = 'flex';
                }}
              />
            ) : null}
            <div style={{ 
              width: '100%', 
              maxWidth: window.innerWidth < 768 ? '100%' : '400px',
              height: window.innerWidth < 768 ? '250px' : '300px',
              backgroundColor: '#f8f9fa',
              display: (viewingProduct.imageUrl || viewingProduct.imageBase64) ? 'none' : 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              fontSize: window.innerWidth < 768 ? '48px' : '64px',
              color: '#6c757d',
              border: '2px dashed #dee2e6',
              borderRadius: '10px'
            }}>
              📦
            </div>
            <div style={{ flex: 1, minWidth: '300px', maxWidth: '500px' }}>
              <h3 style={{ marginBottom: '15px', fontSize: '24px', color: '#333' }}>{viewingProduct.name}</h3>
              <p style={{ marginBottom: '15px', color: '#666', lineHeight: '1.6' }}>{viewingProduct.description}</p>
              <p style={{ fontSize: '20px', color: '#28a745', fontWeight: 'bold', marginBottom: '10px' }}>
                Price: ${viewingProduct.price.toFixed(2)}
              </p>
              <p style={{ color: '#666', marginBottom: '10px' }}>
                Product ID: {viewingProduct.id}
              </p>
              <p style={{ color: '#666', marginBottom: '20px' }}>
                Created: {new Date(viewingProduct.createdAt).toLocaleDateString()}
              </p>
              <div style={{ display: 'flex', gap: '10px' }}>
                {isAdmin && (
                  <>
                    <button 
                      onClick={() => handleEdit(viewingProduct)} 
                      style={{ padding: '10px 20px', backgroundColor: '#007bff', color: 'white', border: 'none', borderRadius: '5px', cursor: 'pointer' }}
                    >
                      ✏️ Edit
                    </button>
                    <button 
                      onClick={() => { handleDelete(viewingProduct.id); setCurrentView('list'); }} 
                      style={{ padding: '10px 20px', backgroundColor: '#dc3545', color: 'white', border: 'none', borderRadius: '5px', cursor: 'pointer' }}
                    >
                      🗑️ Delete
                    </button>
                  </>
                )}
                <button 
                  onClick={() => setCurrentView('list')} 
                  style={{ padding: '10px 20px', backgroundColor: '#6c757d', color: 'white', border: 'none', borderRadius: '5px', cursor: 'pointer' }}
                >
                  ← Back to List
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default ProductList;