
module.exports = {
    testEnvironment: 'jsdom',

    transform: {
        '^.+\\.[jt]sx?$': 'babel-jest',
    },

    moduleNameMapper: {
        '\\.(css)$': '<rootDir>/test/styleMock.cjs',
    },

    setupFilesAfterEnv: ['<rootDir>/src/setupTests.js'],

    testMatch: [
        '**/?(*.)+(test).[jt]s?(x)',
        '**/?(*.)+(spec).[jt]s?(x)',
    ],

    clearMocks: true,
};
