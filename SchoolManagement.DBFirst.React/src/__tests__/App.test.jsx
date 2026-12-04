
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import App from '../App';

jest.mock('axios', () => ({
    create: jest.fn(() => ({
        get: jest.fn().mockResolvedValue({ data: [] }),
        post: jest.fn(),
        interceptors: {
            request: {
                use: jest.fn(),
            },
        },
    })),
}));

jest.mock('../components/TeacherDashboard', () => {
    return function MockTeacherDashboard({ session, onLogout }) {
        return (
            <div>
                <h1>Teacher Dashboard</h1>
                <p>{session.name}</p>
                <button onClick={onLogout}>Teacher Sign out</button>
            </div>
        );
    };
});

jest.mock('../components/AdminDashboard', () => {
    return function MockAdminDashboard({ session, onLogout }) {
        return (
            <div>
                <h1>Admin Dashboard</h1>
                <p>{session.name}</p>
                <button onClick={onLogout}>Admin Sign out</button>
            </div>
        );
    };
});

describe('App role-based dashboard tests', () => {
    beforeEach(() => {
        localStorage.clear();
        jest.clearAllMocks();
    });

    test('displays the Student dashboard for a Student session', async () => {
        localStorage.setItem(
            'schoolSession',
            JSON.stringify({
                token: 'student-token',
                name: 'Test Student',
                email: 'student@test.com',
                role: 'Student',
            })
        );

        render(<App />);

        expect(
            screen.getByRole('heading', { name: 'Welcome, Test Student' })
        ).toBeInTheDocument();

        expect(screen.getByText('My Profile')).toBeInTheDocument();
        expect(screen.queryByText('Teacher Dashboard')).not.toBeInTheDocument();
        expect(screen.queryByText('Admin Dashboard')).not.toBeInTheDocument();

        await waitFor(() => {
            expect(screen.getByText('0 records')).toBeInTheDocument();
        });
    });

    test('displays the Teacher dashboard for a Teacher session', () => {
        localStorage.setItem(
            'schoolSession',
            JSON.stringify({
                token: 'teacher-token',
                name: 'Test Teacher',
                email: 'teacher@test.com',
                role: 'Teacher',
            })
        );

        render(<App />);

        expect(
            screen.getByRole('heading', { name: 'Teacher Dashboard' })
        ).toBeInTheDocument();

        expect(screen.getByText('Test Teacher')).toBeInTheDocument();
        expect(screen.queryByText('Admin Dashboard')).not.toBeInTheDocument();
    });

    test('displays the Admin dashboard for an Admin session', () => {
        localStorage.setItem(
            'schoolSession',
            JSON.stringify({
                token: 'admin-token',
                name: 'Test Admin',
                email: 'admin@test.com',
                role: 'Admin',
            })
        );

        render(<App />);

        expect(
            screen.getByRole('heading', { name: 'Admin Dashboard' })
        ).toBeInTheDocument();

        expect(screen.getByText('Test Admin')).toBeInTheDocument();
        expect(screen.queryByText('Teacher Dashboard')).not.toBeInTheDocument();
    });

    test('does not display a privileged dashboard for an unknown role', () => {
        localStorage.setItem(
            'schoolSession',
            JSON.stringify({
                token: 'unknown-token',
                name: 'Unknown User',
                role: 'Unknown',
            })
        );

        render(<App />);

        expect(
            screen.getByText(/does not have a configured dashboard/i)
        ).toBeInTheDocument();

        expect(screen.queryByText('Teacher Dashboard')).not.toBeInTheDocument();
        expect(screen.queryByText('Admin Dashboard')).not.toBeInTheDocument();
    });

    test('logs out a Teacher and returns to the login screen', async () => {
        localStorage.setItem(
            'schoolSession',
            JSON.stringify({
                token: 'teacher-token',
                name: 'Test Teacher',
                role: 'Teacher',
            })
        );

        render(<App />);

        fireEvent.click(
            screen.getByRole('button', { name: 'Teacher Sign out' })
        );

        await waitFor(() => {
            expect(localStorage.getItem('schoolSession')).toBeNull();
        });

        expect(
            screen.getByRole('heading', {
                name: 'Sign in to your account',
            })
        ).toBeInTheDocument();
    });

    test('displays the login screen when no session exists', () => {
        render(<App />);

        expect(
            screen.getByRole('heading', {
                name: 'Sign in to your account',
            })
        ).toBeInTheDocument();

        expect(screen.getByRole('button', { name: 'Login' })).toBeInTheDocument();
        expect(screen.queryByText('Admin Dashboard')).not.toBeInTheDocument();
        expect(screen.queryByText('Teacher Dashboard')).not.toBeInTheDocument();
    });
});
