# React UI Architecture

## Technology Stack

### Core Framework
- **React 18** - Latest React with concurrent features
- **TypeScript** - Type-safe JavaScript
- **Vite** - Fast build tool and dev server
- **ES2022** - Modern JavaScript features

### HTTP & State Management
- **Axios** - HTTP client for API calls
- **Local Storage** - Client-side state persistence
- **React Hooks** - State and lifecycle management
- **Context API** - Global state sharing

### Styling & UI
- **CSS-in-JS** - Component-scoped styling
- **Responsive Design** - Mobile-first approach
- **Flexbox/Grid** - Modern layout systems
- **CSS Variables** - Dynamic theming

## Component Architecture

```
src/
├── components/
│   ├── Dashboard.tsx      # Main layout component
│   ├── ProductList.tsx    # Product gallery
│   ├── Login.tsx          # Authentication form
│   └── Sidebar.tsx        # Navigation sidebar
├── services/
│   └── api.ts            # API integration layer
├── types/
│   └── index.ts          # TypeScript definitions
├── App.tsx               # Root component
└── main.tsx              # Application entry point
```

## Key Components

### App.tsx - Root Component
```typescript
- Authentication state management
- Route protection logic
- Global error handling
- Theme provider setup
```

### Dashboard.tsx - Main Layout
```typescript
- Sidebar navigation
- Content area routing
- User session management
- Responsive layout grid
```

### ProductList.tsx - Product Gallery
```typescript
- Product grid display
- Image modal viewer
- CRUD operations
- Loading states
- Error handling
```

### Login.tsx - Authentication
```typescript
- Form validation
- JWT token handling
- Error messaging
- Responsive design
```

## State Management Pattern

### Authentication State
```typescript
interface AuthState {
  isAuthenticated: boolean;
  user: User | null;
  token: string | null;
  role: string | null;
}
```

### Product State
```typescript
interface ProductState {
  products: Product[];
  loading: boolean;
  error: string | null;
  selectedProduct: Product | null;
}
```

## API Integration Layer

### Service Architecture
```typescript
// api.ts
class ApiService {
  private baseURL = 'https://localhost:7092/api/v1';
  private token = localStorage.getItem('token');
  
  // Authentication methods
  login(credentials: LoginDto): Promise<AuthResponse>
  
  // Product methods
  getProducts(): Promise<Product[]>
  createProduct(product: ProductDto): Promise<Product>
  updateProduct(id: number, product: ProductDto): Promise<Product>
  deleteProduct(id: number): Promise<boolean>
}
```

### Error Handling Strategy
```typescript
- Network error handling
- HTTP status code mapping
- User-friendly error messages
- Fallback to mock data
- Retry mechanisms
```

## Responsive Design System

### Breakpoints
```css
Mobile: 320px - 768px
Tablet: 768px - 1024px
Desktop: 1024px+
```

### Layout Strategy
- **Mobile-First** - Start with mobile design
- **Progressive Enhancement** - Add features for larger screens
- **Flexible Grid** - CSS Grid and Flexbox
- **Responsive Images** - Adaptive image sizing

### Component Responsiveness
```typescript
// Responsive sidebar
const sidebarStyle = {
  width: isMobile ? '100%' : '250px',
  position: isMobile ? 'fixed' : 'relative',
  transform: isMobile && !isOpen ? 'translateX(-100%)' : 'translateX(0)'
};
```

## Authentication Flow

### Login Process
1. User enters credentials
2. Form validation
3. API call to `/auth/login`
4. JWT token received
5. Token stored in localStorage
6. User redirected to dashboard
7. Token included in subsequent requests

### Token Management
```typescript
// Token storage
localStorage.setItem('token', response.token);

// Token retrieval
const token = localStorage.getItem('token');

// Token validation
const isValidToken = token && !isTokenExpired(token);

// Auto-logout on expiration
if (isTokenExpired(token)) {
  logout();
}
```

## Component Styling Strategy

### CSS-in-JS Pattern
```typescript
const styles = {
  container: {
    display: 'flex',
    flexDirection: 'column' as const,
    minHeight: '100vh',
    background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)'
  },
  
  card: {
    backgroundColor: 'white',
    borderRadius: '12px',
    boxShadow: '0 4px 6px rgba(0, 0, 0, 0.1)',
    padding: '24px',
    margin: '16px'
  }
};
```

### Design System
- **Colors**: Primary, secondary, accent palettes
- **Typography**: Consistent font sizes and weights
- **Spacing**: 8px grid system
- **Shadows**: Elevation system
- **Borders**: Consistent radius values

## Performance Optimizations

### React Optimizations
```typescript
- React.memo for component memoization
- useMemo for expensive calculations
- useCallback for function memoization
- Lazy loading for code splitting
- Virtual scrolling for large lists
```

### Network Optimizations
```typescript
- Request debouncing
- Response caching
- Image optimization
- Bundle splitting
- Tree shaking
```

## Development Workflow

### Build Process
```bash
npm run dev     # Development server
npm run build   # Production build
npm run preview # Preview production build
npm run lint    # Code linting
```

### Hot Module Replacement
- Instant component updates
- State preservation
- Error overlay
- Fast refresh

## Type Safety

### TypeScript Integration
```typescript
interface Product {
  id: number;
  name: string;
  description: string;
  price: number;
  imageUrl?: string;
  createdAt: string;
}

interface ApiResponse<T> {
  success: boolean;
  data: T;
  message?: string;
}
```

### Props Validation
```typescript
interface ProductCardProps {
  product: Product;
  onEdit: (product: Product) => void;
  onDelete: (id: number) => void;
}
```

## Error Boundaries

### Global Error Handling
```typescript
class ErrorBoundary extends React.Component {
  componentDidCatch(error: Error, errorInfo: ErrorInfo) {
    console.error('Application error:', error, errorInfo);
    // Log to monitoring service
  }
  
  render() {
    if (this.state.hasError) {
      return <ErrorFallback />;
    }
    return this.props.children;
  }
}
```