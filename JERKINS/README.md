# Jenkins Configuration for .NET 10 Application

## 📁 Directory Structure

```
D:\AMAZONQ1\JERKINS\                    # Jenkins configuration files
D:\AMAZONQ1\DOTNET\...\DotNet10ProductApp\
├── API\                                # Source code
└── Publish\
    └── API 1.0.2\                      # Published output
```

## 🔧 Files Included

1. **Jenkinsfile** - Pipeline as code configuration
2. **build-and-publish.bat** - Manual build script
3. **jenkins-config.xml** - Jenkins job configuration
4. **README.md** - This file

## 🚀 Usage

### Option 1: Jenkins Pipeline

1. Create a new Pipeline job in Jenkins
2. Point to the `Jenkinsfile` in this directory
3. Run the pipeline

### Option 2: Manual Build

Run the batch script:
```cmd
cd D:\AMAZONQ1\JERKINS
build-and-publish.bat
```

### Option 3: Jenkins Job Configuration

1. Create a new Freestyle project in Jenkins
2. Import the `jenkins-config.xml` configuration
3. Configure parameters:
   - **API_VERSION**: 1.0.2 (default)
   - **BUILD_CONFIGURATION**: Release/Debug

## 📊 Build Process

The build process includes:

1. **Clean** - Remove previous build artifacts
2. **Restore** - Download NuGet packages
3. **Build** - Compile the application
4. **Test** - Run unit tests (if available)
5. **Publish** - Create deployment package
6. **Version** - Generate version.txt file

## 📦 Published Output

Location: `D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2\`

Contents:
- Compiled DLLs
- Configuration files
- Dependencies
- version.txt (build metadata)

## 🔄 Version Management

Current Version: **1.0.2**

To update version:
1. Edit `API_VERSION` in Jenkinsfile
2. Edit `API_VERSION` in build-and-publish.bat
3. Update `defaultValue` in jenkins-config.xml

## 🎯 Environment Variables

- **DOTNET_VERSION**: 10.0
- **API_VERSION**: 1.0.2
- **PROJECT_PATH**: Full path to DotNet10ProductApp
- **PUBLISH_PATH**: Output directory with version

## 📝 Build Artifacts

After successful build:
- Published files in versioned folder
- version.txt with build metadata
- Archived artifacts in Jenkins

## 🔍 Troubleshooting

### Build Fails
- Check .NET 10 SDK is installed
- Verify project path is correct
- Ensure all dependencies are restored

### Publish Fails
- Check write permissions on Publish folder
- Verify disk space available
- Check for locked files

## 🛠️ Maintenance

### Update Version
1. Increment version number in all config files
2. Create new publish folder
3. Run build

### Clean Old Builds
```cmd
cd "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish"
rmdir /s /q "API 1.0.1"
```

## 📞 Support

For issues or questions, refer to the main project documentation.