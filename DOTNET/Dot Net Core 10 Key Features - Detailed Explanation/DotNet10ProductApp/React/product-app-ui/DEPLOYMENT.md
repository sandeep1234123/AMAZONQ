# React UI Deployment Guide

## Quick Deploy (Local Production Server)
```bash
# Windows
deploy.bat

# Or manually
npm run build
npm run serve
```
Access at: http://localhost:3000

## Cloud Deployment Options

### 1. Netlify (Recommended)
1. Push code to GitHub
2. Connect repository to Netlify
3. Build settings are auto-configured via `netlify.toml`

### 2. Vercel
1. Push code to GitHub
2. Connect repository to Vercel
3. SPA routing configured via `vercel.json`

### 3. GitHub Pages
```bash
npm install --save-dev gh-pages
npm run build
npx gh-pages -d dist
```

### 4. AWS S3 + CloudFront
1. Build: `npm run build`
2. Upload `dist/` folder to S3 bucket
3. Configure CloudFront for SPA routing

## Environment Variables
Create `.env.production` for production API endpoints:
```
VITE_API_BASE_URL=https://your-api-domain.com/api/v1
```

## Build Output
- Production files: `dist/` folder
- Optimized and minified
- Ready for static hosting