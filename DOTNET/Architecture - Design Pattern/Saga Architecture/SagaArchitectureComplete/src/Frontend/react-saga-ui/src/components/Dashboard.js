import React, { useState, useEffect } from 'react';
import { Container, Row, Col, Card, Button } from 'react-bootstrap';

function Dashboard() {
  const [metrics, setMetrics] = useState(null);
  const [loading, setLoading] = useState(true);

  const fetchMetrics = async () => {
    try {
      const response = await fetch('https://localhost:7003/api/dashboard');
      if (response.ok) {
        const data = await response.json();
        setMetrics(data);
      }
    } catch (error) {
      console.error('Error fetching metrics:', error);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchMetrics();
    const interval = setInterval(fetchMetrics, 5000); // Refresh every 5 seconds
    return () => clearInterval(interval);
  }, []);

  if (loading) {
    return (
      <Container>
        <div className="text-center mt-5">
          <div className="spinner-border text-primary" role="status">
            <span className="visually-hidden">Loading...</span>
          </div>
        </div>
      </Container>
    );
  }

  return (
    <Container>
      <Row className="mb-4">
        <Col>
          <h2>📊 SAGA Architecture Dashboard</h2>
          <p className="text-muted">Real-time monitoring of distributed order processing</p>
        </Col>
      </Row>

      {metrics && (
        <Row className="g-4">
          <Col md={3}>
            <Card className="metric-card text-center">
              <Card.Body>
                <div className="metric-value">{metrics.totalSagas}</div>
                <div>Total SAGAs</div>
              </Card.Body>
            </Card>
          </Col>
          <Col md={3}>
            <Card className="metric-card text-center">
              <Card.Body>
                <div className="metric-value">{metrics.completedSagas}</div>
                <div>Completed</div>
              </Card.Body>
            </Card>
          </Col>
          <Col md={3}>
            <Card className="metric-card text-center">
              <Card.Body>
                <div className="metric-value">{metrics.activeSagas}</div>
                <div>Active</div>
              </Card.Body>
            </Card>
          </Col>
          <Col md={3}>
            <Card className="metric-card text-center">
              <Card.Body>
                <div className="metric-value">{metrics.successRate.toFixed(1)}%</div>
                <div>Success Rate</div>
              </Card.Body>
            </Card>
          </Col>
        </Row>
      )}

      <Row className="mt-5">
        <Col>
          <Card>
            <Card.Header>
              <h5>🎯 SAGA Architecture Overview</h5>
            </Card.Header>
            <Card.Body>
              <Row>
                <Col md={6}>
                  <h6>📋 What is SAGA Pattern?</h6>
                  <p>
                    The SAGA pattern manages distributed transactions across multiple microservices 
                    by breaking them into a series of smaller, local transactions. Each transaction 
                    updates data within a single service and publishes events to trigger the next step.
                  </p>
                  
                  <h6>🔄 Order Processing Flow</h6>
                  <div className="saga-timeline">
                    <div className="timeline-item">
                      <strong>1. Order Submitted</strong><br />
                      <small>Customer creates order via Order Service</small>
                    </div>
                    <div className="timeline-item">
                      <strong>2. Inventory Reserved</strong><br />
                      <small>Inventory Service reserves products</small>
                    </div>
                    <div className="timeline-item">
                      <strong>3. Payment Processed</strong><br />
                      <small>Payment Service charges customer</small>
                    </div>
                    <div className="timeline-item">
                      <strong>4. Order Completed</strong><br />
                      <small>SAGA orchestrator marks order as complete</small>
                    </div>
                  </div>
                </Col>
                <Col md={6}>
                  <h6>🛠️ Services Running</h6>
                  <ul className="list-unstyled">
                    <li>🔐 <strong>Auth Service</strong> - JWT Authentication (Port 7005)</li>
                    <li>🛒 <strong>Order Service</strong> - Order Management (Port 7001)</li>
                    <li>📦 <strong>Inventory Service</strong> - Stock Management (Port 7002)</li>
                    <li>💳 <strong>Payment Service</strong> - Payment Processing (Port 7004)</li>
                    <li>🎯 <strong>SAGA Orchestrator</strong> - Workflow Coordination (Port 7003)</li>
                  </ul>

                  <h6>🔧 Technology Stack</h6>
                  <ul className="list-unstyled">
                    <li>• .NET 8 Web APIs</li>
                    <li>• MassTransit + RabbitMQ</li>
                    <li>• PostgreSQL Database</li>
                    <li>• React Frontend</li>
                    <li>• JWT Authentication</li>
                  </ul>
                </Col>
              </Row>
            </Card.Body>
          </Card>
        </Col>
      </Row>

      <Button 
        className="refresh-btn"
        onClick={fetchMetrics}
        title="Refresh Dashboard"
      >
        🔄
      </Button>
    </Container>
  );
}

export default Dashboard;