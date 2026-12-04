
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import axios from 'axios';
import TeacherDashboard from '../components/TeacherDashboard';

jest.mock('axios', () => {
    const mockApi = {
        get: jest.fn(),
        post: jest.fn(),
        put: jest.fn(),
        delete: jest.fn(),
        interceptors: {
            request: {
                use: jest.fn(),
            },
        },
    };

    return {
        create: jest.fn(() => mockApi),
        __mockApi: mockApi,
    };
});

describe('TeacherDashboard tests', () => {
    let api;

    const session = {
        token: 'teacher-test-token',
        name: 'Test Teacher',
        email: 'teacher@test.com',
        role: 'Teacher',
    };

    const students = [
        {
            studentId: 1,
            name: 'Test Student',
            admissionNumber: 'STU001',
            class: '10A',
            emailAddress: 'student@test.com',
        },
    ];

    const records = [
        {
            recordId: 101,
            studentName: 'Test Student',
            subject: 'Mathematics',
            assessmentName: 'Unit Test',
            marksObtained: 80,
            maximumMarks: 100,
            academicYear: '2026-2027',
        },
    ];

    beforeEach(() => {
        localStorage.clear();
        jest.clearAllMocks();

        // Reuse the same mocked API instance created by the component.
        api = axios.__mockApi;

        api.get.mockReset();
        api.post.mockReset();
        api.put.mockReset();
        api.delete.mockReset();
    });

    test('displays students and academic records after successful API responses', async () => {
        api.get
            .mockResolvedValueOnce({ data: students })
            .mockResolvedValueOnce({ data: records });

        render(<TeacherDashboard session={session} onLogout={jest.fn()} />);

        expect(
            screen.getByRole('heading', { name: 'Welcome, Test Teacher' })
        ).toBeInTheDocument();

        await waitFor(() => {
            expect(screen.getAllByText('Test Student')).toHaveLength(2);
            expect(screen.getByText('Mathematics')).toBeInTheDocument();
            expect(screen.getByText('Unit Test')).toBeInTheDocument();
        });

        expect(api.get).toHaveBeenCalledWith('/Students');
        expect(api.get).toHaveBeenCalledWith('/AcademicRecords');
        expect(screen.getByText('80 / 100')).toBeInTheDocument();
    });

    test('displays an error when the API request fails', async () => {
        api.get.mockRejectedValue({
            response: {
                data: {
                    message: 'Unable to load teacher data',
                },
            },
        });

        render(<TeacherDashboard session={session} onLogout={jest.fn()} />);

        await waitFor(() => {
            expect(
                screen.getByText(/Unable to load teacher data/i)
            ).toBeInTheDocument();
        });
    });

    test('displays empty-state messages when no students or records exist', async () => {
        api.get
            .mockResolvedValueOnce({ data: [] })
            .mockResolvedValueOnce({ data: [] });

        render(<TeacherDashboard session={session} onLogout={jest.fn()} />);

        await waitFor(() => {
            expect(
                screen.getByText('No students are currently available.')
            ).toBeInTheDocument();

            expect(
                screen.getByText('No academic records yet')
            ).toBeInTheDocument();
        });
    });

    test('opens the create academic record form', async () => {
        api.get
            .mockResolvedValueOnce({ data: students })
            .mockResolvedValueOnce({ data: records });

        render(<TeacherDashboard session={session} onLogout={jest.fn()} />);

        await waitFor(() => {
            expect(screen.getAllByText('Test Student')).toHaveLength(2);
        });

        fireEvent.click(
            screen.getByRole('button', { name: /Add record/i })
        );

        expect(
            screen.getByRole('heading', {
                name: 'Create Academic Record',
            })
        ).toBeInTheDocument();

        expect(screen.getByLabelText('Student')).toBeInTheDocument();
        expect(screen.getByLabelText('Subject')).toBeInTheDocument();
        expect(screen.getByLabelText('Assessment name')).toBeInTheDocument();
        expect(screen.getByLabelText('Marks obtained')).toBeInTheDocument();
        expect(screen.getByLabelText('Maximum marks')).toBeInTheDocument();
        expect(screen.getByLabelText('Academic year')).toBeInTheDocument();
        expect(screen.getByLabelText('Remarks')).toBeInTheDocument();
    });

    test('displays loading messages while API requests are pending', () => {
        api.get.mockReturnValue(new Promise(() => { }));

        render(<TeacherDashboard session={session} onLogout={jest.fn()} />);

        expect(screen.getByText('Loading students...')).toBeInTheDocument();
        expect(
            screen.getByText('Loading academic records...')
        ).toBeInTheDocument();
    });
});
