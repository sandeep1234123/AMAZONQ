# Architecture Overview

This document explains the Onion Architecture approach used in this sample.

## Core Principles
- Dependencies point inwards.
- Domain layer has no external dependencies.
- Application layer defines interfaces which infrastructure implements.
- Infrastructure contains all third-party concerns (DB, messaging, external APIs).
- Presentation (Api) composes dependencies and exposes endpoints.

## Flow Example: Create Customer
1. API receives `POST /api/customers` with payload.
2. Controller constructs `CreateCustomerCommand` and sends to MediatR.
3. `CreateCustomerHandler` (Application) validates / constructs domain entity `Customer`.
4. Handler calls `ICustomerRepository.AddAsync()`.
5. `Infrastructure` implementation `CustomerRepository` persists entity using `AppDbContext`.

## Notes
- Use DTOs in Application layer to decouple API models from domain entities.
- Use FluentValidation (optional) for request validation.
- Unit test Domain and Application layers without Infrastructure by mocking interfaces.
