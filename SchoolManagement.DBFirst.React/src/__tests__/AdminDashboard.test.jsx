
import { render, screen, fireEvent, waitFor, within } from '@testing-library/react';
import axios from 'axios';
import AdminDashboard from '../components/AdminDashboard';

jest.mock('axios', () => {
    let savedRequestInterceptor;

    const mockApi = {
        get: jest.fn(),
        post: jest.fn(),
        put: jest.fn(),
        delete: jest.fn(),
        interceptors: {
            request: {
                use: jest.fn((callback) => {
                    savedRequestInterceptor = callback;
                }),
            },
        },
    };

    return {
        create: jest.fn(() => mockApi),
        __mockApi: mockApi,
        __getRequestInterceptor: () => savedRequestInterceptor,
    };
});

describe('AdminDashboard tests', () => {
    let api;
    let apiData;

    const session = {
        token: 'admin-test-token',
        name: 'Test Admin',
        email: 'admin@test.com',
        role: 'Admin',
    };

    const students = [
        {
            studentId: 1,
            name: 'Asha Student',
            dob: '2010-05-15',
            email: 'asha@test.com',
            admissionNumber: 'STU001',
            class: '10A',
        },
        {
            studentId: 2,
            name: 'Rahul Student',
            dob: '2011-08-20',
            email: 'rahul@test.com',
            admissionNumber: 'STU002',
            class: '9B',
        },
    ];

    const teachers = [
        {
            teacherId: 11,
            name: 'Active Teacher',
            dob: '1985-03-10',
            email: 'active.teacher@test.com',
            employeeNumber: 'TCH001',
            subject: 'Mathematics',
            isActive: true,
        },
        {
            teacherId: 12,
            name: 'Inactive Teacher',
            dob: '1988-07-12',
            email: 'inactive.teacher@test.com',
            employeeNumber: 'TCH002',
            subject: 'Science',
            isActive: false,
        },
    ];

    const records = [
        {
            recordId: 101,
            studentId: 1,
            studentName: 'Asha Student',
            subject: 'Mathematics',
            assessmentName: 'Unit Test',
            marksObtained: 85,
            maximumMarks: 100,
            academicYear: '2026-2027',
            createdByName: 'Active Teacher',
            remarks: 'Good performance',
        },
    ];

    const pendingApplications = [
        {
            applicationId: 501,
            name: 'Pending Teacher',
            email: 'pending.teacher@test.com',
            employeeNumber: 'APP001',
            subject: 'English',
            submittedAt: '2026-12-01T10:00:00',
            status: 'Pending',
        },
    ];

    const onHoldApplications = [
        {
            applicationId: 502,
            name: 'On Hold Teacher',
            email: 'onhold.teacher@test.com',
            employeeNumber: 'APP002',
            subject: 'History',
            submittedAt: '2026-12-02T10:00:00',
            status: 'OnHold',
        },
    ];

    const renderDashboard = () =>
        render(
            <AdminDashboard
                session={session}
                onLogout={jest.fn()}
            />
        );

    const escapeRegExp = (value) =>
        value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

    const openSection = async (sectionName) => {
        const sectionPattern = new RegExp(
            `^${escapeRegExp(sectionName)}$`,
            'i'
        );

        const buttonPattern = new RegExp(
            `^${escapeRegExp(sectionName)}(?:\\s+\\d+)?$`,
            'i'
        );

        fireEvent.click(
            screen.getByRole('button', {
                name: buttonPattern,
            })
        );

        await screen.findByRole('heading', {
            level: 1,
            name: sectionPattern,
        });
    };

    beforeEach(() => {
        localStorage.clear();
        localStorage.setItem('schoolSession', JSON.stringify(session));

        api = axios.__mockApi;

        api.get.mockReset();
        api.post.mockReset();
        api.put.mockReset();
        api.delete.mockReset();

        apiData = {
            '/Students': students,
            '/Teachers': teachers,
            '/AcademicRecords': records,
            '/AdminTeacherApplications': pendingApplications,
            '/AdminTeacherApplications/on-hold': onHoldApplications,
        };

        api.get.mockImplementation((url) =>
            Promise.resolve({
                data: apiData[url] ?? [],
            })
        );

        api.post.mockResolvedValue({ data: {} });
        api.put.mockResolvedValue({ data: {} });
        api.delete.mockResolvedValue({ data: {} });

        jest.spyOn(window, 'confirm').mockReturnValue(true);
    });

    afterEach(() => {
        jest.restoreAllMocks();
    });

    test('displays the Admin dashboard and overview statistics', async () => {
        renderDashboard();

        expect(
            screen.getByText('Welcome, Test Admin')
        ).toBeInTheDocument();

        expect(
            await screen.findByRole('heading', {
                name: 'Welcome to your admin workspace',
            })
        ).toBeInTheDocument();

        await waitFor(() => {
            expect(
                screen.getByRole('button', {
                    name: 'View active students',
                })
            ).toHaveTextContent('2');

            expect(
                screen.getByRole('button', {
                    name: 'View active teachers',
                })
            ).toHaveTextContent('1');

            expect(
                screen.getByRole('button', {
                    name: 'Review pending applications',
                })
            ).toHaveTextContent('1');

            expect(
                screen.getByRole('button', {
                    name: 'View applications on hold',
                })
            ).toHaveTextContent('1');

            expect(
                screen.getByRole('button', {
                    name: 'View academic records',
                })
            ).toHaveTextContent('1');
        });

        expect(api.get).toHaveBeenCalledWith('/Students');
        expect(api.get).toHaveBeenCalledWith('/Teachers');
        expect(api.get).toHaveBeenCalledWith('/AcademicRecords');
        expect(api.get).toHaveBeenCalledWith('/AdminTeacherApplications');
        expect(api.get).toHaveBeenCalledWith(
            '/AdminTeacherApplications/on-hold'
        );
    });

    test('navigates between dashboard sections', async () => {
        renderDashboard();

        await screen.findByRole('heading', {
            name: 'Welcome to your admin workspace',
        });

        await openSection('Students');

        expect(
            await screen.findByText('Asha Student')
        ).toBeInTheDocument();

        await openSection('Teachers');

        expect(
            await screen.findByText('Active Teacher')
        ).toBeInTheDocument();

        await openSection('Academic records');

        expect(
            await screen.findByText('Unit Test')
        ).toBeInTheDocument();

        await openSection('Teacher applications');

        expect(
            await screen.findByText('Pending Teacher')
        ).toBeInTheDocument();
    });

    test('searches and filters student records', async () => {
        renderDashboard();

        await openSection('Students');

        expect(
            await screen.findByText('Asha Student')
        ).toBeInTheDocument();

        expect(screen.getByText('Rahul Student')).toBeInTheDocument();

        fireEvent.change(
            screen.getByRole('textbox', {
                name: 'Search students',
            }),
            {
                target: {
                    value: 'Asha',
                },
            }
        );

        expect(screen.getByText('Asha Student')).toBeInTheDocument();
        expect(screen.queryByText('Rahul Student')).not.toBeInTheDocument();
        expect(screen.getByText('1 shown')).toBeInTheDocument();
    });

    test('opens and submits the Add Student form', async () => {
        renderDashboard();

        await openSection('Students');

        fireEvent.click(
            screen.getByRole('button', {
                name: /\+ Add student/i,
            })
        );

        expect(
            screen.getByRole('heading', {
                name: 'Add student',
            })
        ).toBeInTheDocument();

        fireEvent.change(screen.getByLabelText('Full name'), {
            target: { value: 'New Student' },
        });

        fireEvent.change(screen.getByLabelText('Date of birth'), {
            target: { value: '2012-04-10' },
        });

        fireEvent.change(screen.getByLabelText('Email address'), {
            target: { value: 'new.student@test.com' },
        });

        fireEvent.change(screen.getByLabelText('Admission number'), {
            target: { value: 'STU003' },
        });

        fireEvent.change(screen.getByLabelText('Class'), {
            target: { value: '8A' },
        });

        fireEvent.change(screen.getByLabelText('Temporary password'), {
            target: { value: 'Student@123' },
        });

        fireEvent.click(
            screen.getByRole('button', {
                name: 'Save changes',
            })
        );

        await waitFor(() => {
            expect(api.post).toHaveBeenCalledWith('/Students', {
                name: 'New Student',
                dob: '2012-04-10',
                email: 'new.student@test.com',
                admissionNumber: 'STU003',
                class: '8A',
                password: 'Student@123',
            });
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent('Student created successfully.');
    });

    test('edits an existing student', async () => {
        renderDashboard();

        await openSection('Students');

        await screen.findByText('Asha Student');

        const studentRow = screen.getByRole('row', {
            name: /Asha Student/,
        });

        fireEvent.click(
            within(studentRow).getByRole('button', {
                name: 'Edit',
            })
        );

        expect(
            screen.getByRole('heading', {
                name: 'Edit student',
            })
        ).toBeInTheDocument();

        expect(screen.getByLabelText('Full name')).toHaveValue(
            'Asha Student'
        );

        fireEvent.change(screen.getByLabelText('Full name'), {
            target: { value: 'Asha Updated' },
        });

        fireEvent.click(
            screen.getByRole('button', {
                name: 'Save changes',
            })
        );

        await waitFor(() => {
            expect(api.put).toHaveBeenCalledWith('/Students/1', {
                name: 'Asha Updated',
                dob: '2010-05-15',
                email: 'asha@test.com',
                admissionNumber: 'STU001',
                class: '10A',
            });
        });
    });

    test('deactivates a student only after confirmation', async () => {
        renderDashboard();

        await openSection('Students');

        await screen.findByText('Asha Student');

        const studentRow = screen.getByRole('row', {
            name: /Asha Student/,
        });

        fireEvent.click(
            within(studentRow).getByRole('button', {
                name: 'Deactivate',
            })
        );

        expect(window.confirm).toHaveBeenCalledWith(
            'Deactivate Asha Student? This preserves their existing records.'
        );

        await waitFor(() => {
            expect(api.delete).toHaveBeenCalledWith('/Students/1');
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent('Asha Student was deactivated.');
    });

    test('activates an inactive teacher', async () => {
        renderDashboard();

        await openSection('Teachers');

        await screen.findByText('Inactive Teacher');

        const teacherRow = screen.getByRole('row', {
            name: /Inactive Teacher/,
        });

        expect(
            within(teacherRow).getByText('Inactive')
        ).toBeInTheDocument();

        fireEvent.click(
            within(teacherRow).getByRole('button', {
                name: 'Activate',
            })
        );

        expect(window.confirm).toHaveBeenCalledWith(
            'Activate Inactive Teacher? They will be able to sign in again.'
        );

        await waitFor(() => {
            expect(api.put).toHaveBeenCalledWith(
                '/Teachers/12/reactivate'
            );
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent('Inactive Teacher was activated successfully.');
    });

    test('deactivates an active teacher', async () => {
        renderDashboard();

        await openSection('Teachers');

        await screen.findByText('Active Teacher');

        const teacherRow = screen.getByRole('row', {
            name: /Active Teacher/,
        });

        fireEvent.click(
            within(teacherRow).getByRole('button', {
                name: 'Deactivate',
            })
        );

        await waitFor(() => {
            expect(api.delete).toHaveBeenCalledWith('/Teachers/11');
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent('Active Teacher was deactivated.');
    });

    test('permanently deletes a teacher after confirmation', async () => {
        renderDashboard();

        await openSection('Teachers');

        await screen.findByText('Active Teacher');

        const teacherRow = screen.getByRole('row', {
            name: /Active Teacher/,
        });

        fireEvent.click(
            within(teacherRow).getByRole('button', {
                name: 'Delete Permanently',
            })
        );

        expect(window.confirm).toHaveBeenCalled();

        await waitFor(() => {
            expect(api.delete).toHaveBeenCalledWith(
                '/Teachers/11/permanent'
            );
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent(
            "Active Teacher's teacher profile was permanently deleted."
        );
    });

    test('approves a pending teacher application with review notes', async () => {
        renderDashboard();

        await openSection('Teacher applications');

        await screen.findByText('Pending Teacher');

        const applicationRow = screen.getByRole('row', {
            name: /Pending Teacher/,
        });

        fireEvent.click(
            within(applicationRow).getByRole('button', {
                name: 'Approve',
            })
        );

        expect(
            screen.getByRole('heading', {
                name: 'Approve application',
            })
        ).toBeInTheDocument();

        fireEvent.change(
            screen.getByLabelText('Review notes (optional)'),
            {
                target: {
                    value: 'Documents verified successfully.',
                },
            }
        );

        fireEvent.click(
            screen.getByRole('button', {
                name: 'Confirm approve',
            })
        );

        await waitFor(() => {
            expect(api.put).toHaveBeenCalledWith(
                '/AdminTeacherApplications/501/approve',
                {
                    reviewNotes: 'Documents verified successfully.',
                }
            );
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent('Application approved successfully.');
    });

    test('puts a pending teacher application on hold', async () => {
        renderDashboard();

        await openSection('Teacher applications');

        await screen.findByText('Pending Teacher');

        const applicationRow = screen.getByRole('row', {
            name: /Pending Teacher/,
        });

        fireEvent.click(
            within(applicationRow).getByRole('button', {
                name: 'Hold',
            })
        );

        fireEvent.change(
            screen.getByLabelText('Review notes (optional)'),
            {
                target: {
                    value: 'Additional documents required.',
                },
            }
        );

        fireEvent.click(
            screen.getByRole('button', {
                name: 'Confirm hold',
            })
        );

        await waitFor(() => {
            expect(api.put).toHaveBeenCalledWith(
                '/AdminTeacherApplications/501/hold',
                {
                    reviewNotes: 'Additional documents required.',
                }
            );
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent('Application put on hold successfully.');
    });

    test('resumes an application that is on hold', async () => {
        renderDashboard();

        await openSection('Teacher applications');

        await screen.findByText('On Hold Teacher');

        const applicationRow = screen.getByRole('row', {
            name: /On Hold Teacher/,
        });

        fireEvent.click(
            within(applicationRow).getByRole('button', {
                name: 'Resume',
            })
        );

        await waitFor(() => {
            expect(api.put).toHaveBeenCalledWith(
                '/AdminTeacherApplications/502/resume'
            );
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent('Application resumed successfully.');
    });

    test('rejects a teacher application', async () => {
        renderDashboard();

        await openSection('Teacher applications');

        await screen.findByText('Pending Teacher');

        const applicationRow = screen.getByRole('row', {
            name: /Pending Teacher/,
        });

        fireEvent.click(
            within(applicationRow).getByRole('button', {
                name: 'Reject',
            })
        );

        fireEvent.click(
            screen.getByRole('button', {
                name: 'Confirm reject',
            })
        );

        await waitFor(() => {
            expect(api.put).toHaveBeenCalledWith(
                '/AdminTeacherApplications/501/reject',
                {
                    reviewNotes: null,
                }
            );
        });

        expect(
            await screen.findByRole('status')
        ).toHaveTextContent('Application rejected successfully.');
    });

    test('displays academic records and opens the create record form', async () => {
        renderDashboard();

        await openSection('Academic records');

        expect(
            await screen.findByText('Unit Test')
        ).toBeInTheDocument();

        expect(screen.getByText('85 / 100')).toBeInTheDocument();

        fireEvent.click(
            screen.getByRole('button', {
                name: /\+ Add record/i,
            })
        );

        expect(
            screen.getByRole('heading', {
                name: 'Add academic record',
            })
        ).toBeInTheDocument();

        expect(screen.getByLabelText('Student')).toBeInTheDocument();
        expect(screen.getByLabelText('Subject')).toBeInTheDocument();
        expect(screen.getByLabelText('Assessment name')).toBeInTheDocument();
        expect(screen.getByLabelText('Marks obtained')).toBeInTheDocument();
        expect(screen.getByLabelText('Maximum marks')).toBeInTheDocument();
        expect(screen.getByLabelText('Academic year')).toBeInTheDocument();

        expect(
            screen.getByLabelText('Remarks (optional)')
        ).toBeInTheDocument();
    });

    test('creates an academic record with numeric marks and student ID', async () => {
        renderDashboard();

        await openSection('Academic records');

        await screen.findByText('Unit Test');

        fireEvent.click(
            screen.getByRole('button', {
                name: /\+ Add record/i,
            })
        );

        fireEvent.change(screen.getByLabelText('Student'), {
            target: { value: '1' },
        });

        fireEvent.change(screen.getByLabelText('Subject'), {
            target: { value: 'Science' },
        });

        fireEvent.change(screen.getByLabelText('Assessment name'), {
            target: { value: 'Term Examination' },
        });

        fireEvent.change(screen.getByLabelText('Marks obtained'), {
            target: { value: '90' },
        });

        fireEvent.change(screen.getByLabelText('Maximum marks'), {
            target: { value: '100' },
        });

        fireEvent.change(screen.getByLabelText('Academic year'), {
            target: { value: '2026-2027' },
        });

        fireEvent.change(
            screen.getByLabelText('Remarks (optional)'),
            {
                target: { value: 'Excellent work' },
            }
        );

        fireEvent.click(
            screen.getByRole('button', {
                name: 'Save changes',
            })
        );

        await waitFor(() => {
            expect(api.post).toHaveBeenCalledWith('/AcademicRecords', {
                studentId: 1,
                subject: 'Science',
                assessmentName: 'Term Examination',
                marksObtained: 90,
                maximumMarks: 100,
                academicYear: '2026-2027',
                remarks: 'Excellent work',
            });
        });
    });

    test('displays an API error when dashboard data cannot be loaded', async () => {
        api.get.mockImplementation((url) => {
            if (url === '/Students') {
                return Promise.reject({
                    response: {
                        data: {
                            message: 'Unable to load students',
                        },
                    },
                });
            }

            return Promise.resolve({
                data: apiData[url] ?? [],
            });
        });

        renderDashboard();

        expect(
            await screen.findByRole('alert')
        ).toHaveTextContent(
            'Some dashboard information could not be loaded.'
        );

        expect(screen.getByRole('alert')).toHaveTextContent(
            'students: Unable to load students'
        );
    });

    test('displays a loading message while dashboard data is pending', () => {
        api.get.mockReturnValue(new Promise(() => { }));

        renderDashboard();

        expect(
            screen.getByText('Loading your dashboard...')
        ).toBeInTheDocument();
    });

    test('calls the logout callback when Sign out is clicked', async () => {
        const onLogout = jest.fn();

        render(
            <AdminDashboard
                session={session}
                onLogout={onLogout}
            />
        );

        await screen.findByRole('heading', {
            name: 'Welcome to your admin workspace',
        });

        fireEvent.click(
            screen.getByRole('button', {
                name: /Sign out/i,
            })
        );

        expect(onLogout).toHaveBeenCalledTimes(1);
    });

    test('attaches the saved Admin JWT to API requests', () => {
        const interceptor = axios.__getRequestInterceptor();

        expect(interceptor).toEqual(expect.any(Function));

        const config = {
            headers: {},
        };

        const result = interceptor(config);

        expect(result.headers.Authorization).toBe(
            'Bearer admin-test-token'
        );
    });
});
