import React, { useState, useEffect } from 'react';
import { Container, Row, Col, Card, Table, Badge, Button } from 'react-bootstrap';

function SagaMonitor() {
  const [sagas, setSagas] = useState([]);
  const [loading, setLoading] = useState(true);

  const fetchSagas = async () => {
    try {
      const response = await fetch('https://localhost:7003/api/sagas');
      if (response.ok) {
        const data = await response.json();
        setSagas(data);
      }
    } catch (error) {
      console.error('Error fetching SAGAs:', error);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchSagas();
    const interval = setInterval(fetchSagas, 3000); // Refresh every 3 seconds
    return () => clearInterval(interval);
  }, []);

  const getStatusBadge = (state) => {
    const statusMap = {
      'Initial': { variant: 'warning', text: '🟡 Submitted' },
      'InventoryReservation': { variant: 'info', text: '📦 Reserving' },
      'PaymentProcessing': { variant: 'primary', text: '💳 Processing' },
      'Final': { variant: 'success', text: '✅ Completed' },
      'Cancelled': { variant: 'danger', text: '❌ Cancelled' }
    };

    const status = statusMap[state] || { variant: 'secondary', text: state };
    return <Badge bg={status.variant}>{status.text}</Badge>;
  };

  const formatDuration = (createdAt, updatedAt) => {
    const start = new Date(createdAt);
    const end = new Date(updatedAt);
    const diffMs = end - start;
    const diffSecs = Math.floor(diffMs / 1000);
    
    if (diffSecs < 60) return `${diffSecs}s`;
    const diffMins = Math.floor(diffSecs / 60);
    if (diffMins < 60) return `${diffMins}m ${diffSecs % 60}s`;
    const diffHours = Math.floor(diffMins / 60);
    return `${diffHours}h ${diffMins % 60}m`;
  };

  if (loading) {
    return (
      <Container>
        <div className="text-center mt-5">
          <div className="spinner-border text-primary" role="status">
            <span className="visually-hidden">Loading SAGAs...</span>
          </div>
        </div>
      </Container>
    );
  }

  return (
    <Container>
      <Row className="mb-4">
        <Col>
          <div className="d-flex justify-content-between align-items-center">
            <div>
              <h2>🎯 SAGA Monitor</h2>
              <p className="text-muted">Real-time tracking of distributed transactions</p>
            </div>
            <Button variant="outline-primary" onClick={fetchSagas}>
              🔄 Refresh
            </Button>
          </div>
        </Col>
      </Row>

      <Row>
        <Col>
          <Card>
            <Card.Header>
              <h5>📊 Active & Recent SAGAs ({sagas.length})</h5>
            </Card.Header>
            <Card.Body>
              {sagas.length > 0 ? (
                <Table responsive hover>
                  <thead>
                    <tr>
                      <th>Order ID</th>
                      <th>Status</th>
                      <th>Customer</th>
                      <th>Amount</th>
                      <th>Duration</th>
                      <th>Created</th>
                      <th>Last Updated</th>
                    </tr>
                  </thead>
                  <tbody>
                    {sagas.map(saga => (
                      <tr key={saga.orderId}>
                        <td>
                          <code>{saga.orderId.substring(0, 8)}...</code>
                        </td>
                        <td>{getStatusBadge(saga.currentState)}</td>
                        <td>{saga.customerId.substring(0, 8)}...</td>
                        <td>${saga.totalAmount.toFixed(2)}</td>
                        <td>{formatDuration(saga.createdAt, saga.updatedAt)}</td>
                        <td>{new Date(saga.createdAt).toLocaleTimeString()}</td>
                        <td>{new Date(saga.updatedAt).toLocaleTimeString()}</td>
                      </tr>
                    ))}
                  </tbody>
                </Table>
              ) : (
                <div className="text-center py-5">
                  <h5 className="text-muted">No SAGAs found</h5>
                  <p>Create an order to see SAGA workflows in action</p>
                </div>
              )}
            </Card.Body>
          </Card>
        </Col>
      </Row>

      <Row className="mt-4">
        <Col>
          <Card>
            <Card.Header>
              <h5>🔍 SAGA State Explanation</h5>
            </Card.Header>
            <Card.Body>
              <Row>
                <Col md={6}>
                  <h6>✅ Success States</h6>
                  <ul>
                    <li><Badge bg="warning">🟡 Submitted</Badge> - Order received, starting workflow</li>
                    <li><Badge bg="info">📦 Reserving</Badge> - Checking and reserving inventory</li>
                    <li><Badge bg="primary">💳 Processing</Badge> - Processing payment</li>
                    <li><Badge bg="success">✅ Completed</Badge> - Order successfully completed</li>
                  </ul>
                </Col>
                <Col md={6}>
                  <h6>❌ Failure States</h6>
                  <ul>
                    <li><Badge bg="danger">❌ Cancelled</Badge> - Order cancelled due to failure</li>
                  </ul>
                  
                  <h6>🔄 Compensation Logic</h6>
                  <p className="small text-muted">
                    When payment fails after inventory is reserved, the system automatically 
                    releases the reserved inventory and cancels the order. This ensures 
                    data consistency across all services.
                  </p>
                </Col>
              </Row>
            </Card.Body>
          </Card>
        </Col>
      </Row>
    </Container>
  );
}

export default SagaMonitor;