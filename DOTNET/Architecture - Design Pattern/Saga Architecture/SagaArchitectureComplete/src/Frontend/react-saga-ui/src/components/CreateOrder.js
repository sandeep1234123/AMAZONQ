import React, { useState, useEffect } from 'react';
import { Container, Row, Col, Card, Form, Button, Alert, Table } from 'react-bootstrap';

function CreateOrder() {
  const [products, setProducts] = useState([]);
  const [selectedItems, setSelectedItems] = useState([]);
  const [customerEmail, setCustomerEmail] = useState('');
  const [loading, setLoading] = useState(false);
  const [message, setMessage] = useState('');
  const [messageType, setMessageType] = useState('');

  useEffect(() => {
    fetchProducts();
  }, []);

  const fetchProducts = async () => {
    try {
      const response = await fetch('https://localhost:7001/api/products');
      if (response.ok) {
        const data = await response.json();
        setProducts(data);
      }
    } catch (error) {
      console.error('Error fetching products:', error);
    }
  };

  const addItem = (product) => {
    const existingItem = selectedItems.find(item => item.productId === product.id);
    if (existingItem) {
      setSelectedItems(selectedItems.map(item =>
        item.productId === product.id
          ? { ...item, quantity: item.quantity + 1 }
          : item
      ));
    } else {
      setSelectedItems([...selectedItems, {
        productId: product.id,
        productName: product.name,
        quantity: 1,
        unitPrice: product.price
      }]);
    }
  };

  const removeItem = (productId) => {
    setSelectedItems(selectedItems.filter(item => item.productId !== productId));
  };

  const updateQuantity = (productId, quantity) => {
    if (quantity <= 0) {
      removeItem(productId);
    } else {
      setSelectedItems(selectedItems.map(item =>
        item.productId === productId
          ? { ...item, quantity: parseInt(quantity) }
          : item
      ));
    }
  };

  const getTotalAmount = () => {
    return selectedItems.reduce((total, item) => total + (item.quantity * item.unitPrice), 0);
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (selectedItems.length === 0) {
      setMessage('Please add at least one item to your order');
      setMessageType('danger');
      return;
    }

    setLoading(true);
    setMessage('');

    try {
      const token = localStorage.getItem('token');
      const response = await fetch('https://localhost:7001/api/orders', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${token}`
        },
        body: JSON.stringify({
          customerId: '123e4567-e89b-12d3-a456-426614174000', // Demo customer ID
          customerEmail: customerEmail,
          items: selectedItems.map(item => ({
            productId: item.productId,
            quantity: item.quantity
          }))
        })
      });

      if (response.ok) {
        const data = await response.json();
        setMessage(`✅ Order created successfully! Order ID: ${data.orderId}. SAGA workflow started.`);
        setMessageType('success');
        setSelectedItems([]);
        setCustomerEmail('');
      } else {
        const errorData = await response.json();
        setMessage(`❌ Error creating order: ${errorData.title || 'Unknown error'}`);
        setMessageType('danger');
      }
    } catch (error) {
      setMessage('❌ Connection error. Please ensure Order Service is running.');
      setMessageType('danger');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Container>
      <Row className="mb-4">
        <Col>
          <h2>➕ Create New Order</h2>
          <p className="text-muted">Select products and create an order to start the SAGA workflow</p>
        </Col>
      </Row>

      {message && (
        <Row className="mb-4">
          <Col>
            <Alert variant={messageType}>{message}</Alert>
          </Col>
        </Row>
      )}

      <Row>
        <Col md={8}>
          <Card>
            <Card.Header>
              <h5>📦 Available Products</h5>
            </Card.Header>
            <Card.Body>
              <Row>
                {products.map(product => (
                  <Col md={6} key={product.id} className="mb-3">
                    <Card className="h-100">
                      <Card.Body>
                        <h6>{product.name}</h6>
                        <p className="text-muted mb-2">{product.category}</p>
                        <p className="h5 text-primary">${product.price}</p>
                        <p className="text-muted">Stock: {product.stockQuantity}</p>
                        <Button 
                          size="sm" 
                          onClick={() => addItem(product)}
                          disabled={product.stockQuantity === 0}
                        >
                          Add to Order
                        </Button>
                      </Card.Body>
                    </Card>
                  </Col>
                ))}
              </Row>
            </Card>
          </Card>
        </Col>

        <Col md={4}>
          <Card>
            <Card.Header>
              <h5>🛒 Order Summary</h5>
            </Card.Header>
            <Card.Body>
              <Form onSubmit={handleSubmit}>
                <Form.Group className="mb-3">
                  <Form.Label>Customer Email</Form.Label>
                  <Form.Control
                    type="email"
                    value={customerEmail}
                    onChange={(e) => setCustomerEmail(e.target.value)}
                    placeholder="customer@example.com"
                    required
                  />
                </Form.Group>

                {selectedItems.length > 0 ? (
                  <>
                    <Table size="sm">
                      <thead>
                        <tr>
                          <th>Item</th>
                          <th>Qty</th>
                          <th>Price</th>
                          <th></th>
                        </tr>
                      </thead>
                      <tbody>
                        {selectedItems.map(item => (
                          <tr key={item.productId}>
                            <td>{item.productName}</td>
                            <td>
                              <Form.Control
                                type="number"
                                size="sm"
                                min="1"
                                value={item.quantity}
                                onChange={(e) => updateQuantity(item.productId, e.target.value)}
                                style={{ width: '60px' }}
                              />
                            </td>
                            <td>${(item.quantity * item.unitPrice).toFixed(2)}</td>
                            <td>
                              <Button
                                variant="outline-danger"
                                size="sm"
                                onClick={() => removeItem(item.productId)}
                              >
                                ×
                              </Button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </Table>

                    <hr />
                    <div className="d-flex justify-content-between mb-3">
                      <strong>Total: ${getTotalAmount().toFixed(2)}</strong>
                    </div>

                    <Button 
                      type="submit" 
                      className="w-100"
                      disabled={loading}
                    >
                      {loading ? 'Creating Order...' : 'Create Order & Start SAGA'}
                    </Button>
                  </>
                ) : (
                  <p className="text-muted text-center">No items selected</p>
                )}
              </Form>
            </Card.Body>
          </Card>
        </Col>
      </Row>
    </Container>
  );
}

export default CreateOrder;