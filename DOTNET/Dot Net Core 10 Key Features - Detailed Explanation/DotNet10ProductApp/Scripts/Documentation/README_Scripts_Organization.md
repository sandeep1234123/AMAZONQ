# ProductApp Scripts Organization - Version 1.0.1

## Overview
This folder contains organized, sequential batch scripts for building, running, and deploying the ProductApp (.NET 10 + React).

## Script Organization

### 🏗️ Build Scripts
- **01_API_Build_Version_1.0.1.bat** - Builds .NET 10 API only
- **02_React_Build_Version_1.0.1.bat** - Builds React UI only  
- **03_Full_Build_Version_1.0.1.bat** - Builds complete application

### 🚀 Development Scripts
- **04_API_Run_Development.bat** - Runs API with Swagger UI
- **05_React_Run_Development.bat** - Runs React development server
- **06_Full_Development_Server.bat** - Runs both API and React servers

### 📦 Deployment Scripts
- **07_Deploy_Production.bat** - Creates production deployment package

### 🧹 Maintenance Scripts
- **08_Cleanup_Project.bat** - Cleans build artifacts and old files
- **09_Project_Manager.bat** - Main menu interface for all operations

## Directory Structure

```
Scripts/
├── 01_API_Build_Version_1.0.1.bat
├── 02_React_Build_Version_1.0.1.bat
├── 03_Full_Build_Version_1.0.1.bat
├── 04_API_Run_Development.bat
├── 05_React_Run_Development.bat
├── 06_Full_Development_Server.bat
├── 07_Deploy_Production.bat
├── 08_Cleanup_Project.bat
├── 09_Project_Manager.bat
├── Publish/                          (Generated)
│   ├── API_Version_1.0.1/
│   ├── React_Version_1.0.1/
│   └── Full_Version_1.0.1/
└── Deploy/                           (Generated)
    └── Production_Version_1.0.1/
```

## Usage Instructions

### Quick Start
1. Run `09_Project_Manager.bat` for interactive menu
2. Or run individual scripts in sequence as needed

### Development Workflow
1. **Development**: Run `06_Full_Development_Server.bat`
2. **Build**: Run `03_Full_Build_Version_1.0.1.bat`
3. **Deploy**: Run `07_Deploy_Production.bat`
4. **Cleanup**: Run `08_Cleanup_Project.bat`

### Individual Component Development
- **API Only**: Use `01_API_Build_Version_1.0.1.bat` and `04_API_Run_Development.bat`
- **React Only**: Use `02_React_Build_Version_1.0.1.bat` and `05_React_Run_Development.bat`

## Output Locations

### Build Outputs
- **API**: `Scripts/Publish/API_Version_1.0.1/`
- **React UI**: `Scripts/Publish/React_Version_1.0.1/`
- **Full App**: `Scripts/Publish/Full_Version_1.0.1/`

### Deployment Package
- **Production**: `Scripts/Deploy/Production_Version_1.0.1/`

## Development URLs
- **API + Swagger**: https://localhost:7092/swagger
- **React UI**: http://localhost:3000
- **API Base**: https://localhost:7092

## Version Information
- **Version**: 1.0.1
- **API Framework**: .NET 10
- **UI Framework**: React + TypeScript + Vite
- **Build Date**: Generated automatically in version.json files

## Features
- ✅ Sequential script numbering for clear workflow
- ✅ Automatic version tracking in output files
- ✅ Organized publish/deploy directory structure
- ✅ Development server automation with browser launch
- ✅ Production deployment with configuration
- ✅ Project cleanup and maintenance
- ✅ Interactive project manager interface
- ✅ Error handling and status reporting

## Cleanup Information
The `08_Cleanup_Project.bat` script removes:
- Old duplicate script folders (Build/, Deploy/, Development/)
- Old individual script files
- .NET bin/obj folders
- React dist/cache folders
- IDE temporary files
- Previous publish/deploy directories

This ensures a clean, organized project structure with only the new sequential scripts.