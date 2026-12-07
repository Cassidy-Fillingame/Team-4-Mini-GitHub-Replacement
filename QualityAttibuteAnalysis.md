
# Quality Attribute Analysis – MiniGitHub

## 1. Introduction

Quality attributes describe how well an application works beyond its basic features. They help explain what makes an application safe, reliable, and easy to maintain.

For our MiniGitHub project, we focused on three quality attributes: Security, Modifiability, and Availability.

## 2. Security

Security means keeping user accounts and information safe. We want to make sure that users can only access the features they are allowed to use.

In MiniGitHub, users have to log in to access protected features. The application uses JWT authentication to identify users and role-based authorization to control what different users can access.

For example, a student should not be able to access features that are only meant for an instructor.

Security is important because we want to protect user information and prevent unauthorized access.

## 3. Modifiability

Modifiability means making the application easy for developers to update, fix, and add new features.

Our MiniGitHub project uses a layered architecture. This separates different parts of the application, such as the client, API, application logic, domain, and database.

For example, if we need to change something on the user interface, we can work mainly in the client layer without having to rewrite the entire application.

Modifiability is important because it makes the project easier to maintain and improve as we add more features.

## 4. Availability

Availability means making sure users can access and use the application when they need it.

For MiniGitHub to work, the client, API, and database need to be running and communicating with each other.

For example, when a student logs in or submits an assignment, the application needs to be available so the request can be processed.

Availability is important because users need to be able to access their assignments, repositories, and submissions without unnecessary interruptions.

## 5. Conclusion

Security, Modifiability, and Availability are important qualities for our MiniGitHub application.

Security helps protect user accounts and information. Modifiability makes it easier for developers to update and improve the application. Availability helps ensure users can access the application when they need it.

Together, these quality attributes help make MiniGitHub a safer, more maintainable, and more reliable application.

