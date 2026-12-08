import React from 'react';
import { Navbar, Nav, NavDropdown, Container } from 'react-bootstrap';
import { LinkContainer } from 'react-router-bootstrap';

function Navigation({ user, onLogout }) {
  return (
    <Navbar bg="primary" variant="dark" expand="lg">
      <Container>
        <Navbar.Brand>🎯 SAGA Architecture Demo</Navbar.Brand>
        <Navbar.Toggle aria-controls="basic-navbar-nav" />
        <Navbar.Collapse id="basic-navbar-nav">
          <Nav className="me-auto">
            <LinkContainer to="/">
              <Nav.Link>📊 Dashboard</Nav.Link>
            </LinkContainer>
            <LinkContainer to="/orders">
              <Nav.Link>🛒 Orders</Nav.Link>
            </LinkContainer>
            <LinkContainer to="/create-order">
              <Nav.Link>➕ Create Order</Nav.Link>
            </LinkContainer>
            <LinkContainer to="/saga-monitor">
              <Nav.Link>🎯 SAGA Monitor</Nav.Link>
            </LinkContainer>
          </Nav>
          <Nav>
            <NavDropdown title={`👤 ${user.username} (${user.role})`} id="user-dropdown">
              <NavDropdown.Item onClick={onLogout}>
                🚪 Logout
              </NavDropdown.Item>
            </NavDropdown>
          </Nav>
        </Navbar.Collapse>
      </Container>
    </Navbar>
  );
}

export default Navigation;